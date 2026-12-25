// Constellation - IntelliStar data aggregation and affiliate management system
// Copyright (C) 2026 sudokoko/nekosrc. Licensed under AGPL-3.0.
// 
// Brought to you by the OwO Telecom Crew™. OGs of the TWC in the IND/BLI.
// 
// First came Azmo. Then there was Brick, and lo, it was Biatch. And now... Aria. The
// old texts spoke of a fourth, one whose name would fall soft as a hymn, and I spent
// years bracing for her. Nobody warned me she would be the one worth staying for.
// 
// inquiries@theweather.company

using System.Diagnostics;
using System.Threading.Channels;
using Constellation.Core.Shared;
using Constellation.Core.Shared.Configuration;

namespace Constellation.Server.Video.Pipeline;

/// <summary>
///     Publishes transport stream chunks at the rate of their PCR.
/// </summary>
/// <param name="options">The pacing options.</param>
/// <param name="broadcaster">Receives the paced chunks.</param>
/// <param name="logger">The logger of the feed.</param>
internal sealed class TransportStreamPacer(PacingOptions options, TransportStreamBroadcaster broadcaster, ILogger logger)
{
    private readonly long lookahead =
        (options.Delay + TimeSpan.FromSeconds(1)).Ticks * TransportStream.PcrClockHz / TimeSpan.TicksPerSecond;

    private readonly Channel<byte[]> queue = Channel.CreateBounded<byte[]>(new BoundedChannelOptions(options.BufferChunks)
    {
        FullMode     = BoundedChannelFullMode.Wait,
        SingleReader = true,
        SingleWriter = true,
    });

    private bool anchored;
    private long anchorTimestamp;
    private long elapsed;
    private long lastPcr;
    private long playedPcr = -1;

    /// <summary>
    ///     Marks the end of the stream. Queued chunks are still published.
    /// </summary>
    public void Complete() => this.queue.Writer.TryComplete();

    /// <summary>
    ///     Queues a chunk, waiting while the queue is too far ahead or full.
    /// </summary>
    /// <param name="chunk">The transport stream packets to queue.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that completes when the chunk is queued.</returns>
    public async ValueTask EnqueueAsync(byte[] chunk, CancellationToken cancellationToken)
    {
        if (TransportStream.TryReadPcr(chunk, out long pcr, out _))
        {
            Interlocked.CompareExchange(ref this.playedPcr, pcr, -1);
            while (Step(Volatile.Read(ref this.playedPcr), pcr) > this.lookahead && this.queue.Reader.Count > 0)
                await Task.Delay(10, cancellationToken);
        }

        await this.queue.Writer.WriteAsync(chunk, cancellationToken);
    }

    /// <summary>
    ///     Publishes the queued chunks on schedule.
    /// </summary>
    /// <param name="cancellationToken">Stops the playout.</param>
    /// <returns>A task that completes when the stream has ended and all chunks are published.</returns>
    /// <exception cref="InvalidOperationException">Pacing failed unexpectedly.</exception>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            await foreach (byte[] chunk in this.queue.Reader.ReadAllAsync(cancellationToken))
            {
                if (TransportStream.TryReadPcr(chunk, out long pcr, out _))
                {
                    await this.WaitForScheduleAsync(pcr, cancellationToken);
                    Volatile.Write(ref this.playedPcr, pcr);
                }

                broadcaster.Publish(chunk);
            }
        }
        catch (OperationCanceledException exception)
        {
            this.queue.Writer.TryComplete(exception);
            throw;
        }
        catch (Exception exception)
        {
            InvalidOperationException failure = new("Transport stream pacing failed.", exception);
            this.queue.Writer.TryComplete(failure);
            throw failure;
        }
    }

    private async Task WaitForScheduleAsync(long pcr, CancellationToken cancellationToken)
    {
        bool hold = !this.anchored;
        if (this.anchored)
        {
            this.elapsed += Step(this.lastPcr, pcr);
            this.lastPcr =  pcr;

            TimeSpan due = TimeSpan.FromSeconds((double)this.elapsed / TransportStream.PcrClockHz);
            TimeSpan delay = due - Stopwatch.GetElapsedTime(this.anchorTimestamp);

            if (delay.Duration() <= options.MaxDrift)
            {
                if (delay > TimeSpan.Zero) await Task.Delay(delay, cancellationToken);
                return;
            }

            logger.Debug("Pacing re-synchronised, stream was {Drift} off schedule", delay);
            hold = this.queue.Reader.Count == 0;
        }

        if (hold && options.Delay > TimeSpan.Zero) await Task.Delay(options.Delay, cancellationToken);

        this.lastPcr         = pcr;
        this.elapsed         = 0;
        this.anchorTimestamp = Stopwatch.GetTimestamp();
        this.anchored        = true;
    }

    private static long Step(long from, long to)
    {
        long step = (to - from + TransportStream.PcrModulus) % TransportStream.PcrModulus;
        return step > TransportStream.PcrModulus / 2
            ? step - TransportStream.PcrModulus
            : step;
    }
}
