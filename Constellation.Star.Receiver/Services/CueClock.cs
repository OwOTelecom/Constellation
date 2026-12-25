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

using Constellation.Core.Shared;

namespace Constellation.Star.Receiver.Services;

/// <summary>
///     Tracks the stream position in playout and signals when cue points are reached.
/// </summary>
public sealed class CueClock
{
    private readonly Lock @lock = new();
    private readonly List<(long Target, TaskCompletionSource Source)> pending = [];

    private long last = -1;
    private DateTime observed;

    /// <summary>
    ///     Updates the position from the first program clock reference (PCR) in a chunk, if any.
    /// </summary>
    /// <param name="chunk">The transport stream data that was played.</param>
    public void Observe(ReadOnlySpan<byte> chunk)
    {
        if (TransportStream.TryReadPcr(chunk, out long pcr, out _)) this.Observe(pcr);
    }

    /// <summary>
    ///     Updates the position and releases the waits whose cue point was reached.
    /// </summary>
    /// <param name="pcr">The played PCR in 27 MHz ticks.</param>
    /// <remarks>
    ///     A jump backwards or of more than five seconds counts as a restart and fails all pending waits.
    /// </remarks>
    public void Observe(long pcr)
    {
        lock (this.@lock)
        {
            bool restarted = this.last >= 0 && Wrap(pcr - this.last) > TransportStream.PcrClockHz * 5;
            this.last     = pcr;
            this.observed = DateTime.UtcNow;

            for (int i = this.pending.Count - 1; i >= 0; i--)
            {
                (long target, TaskCompletionSource source) = this.pending[i];
                if (restarted)
                    source.TrySetException(new TimeoutException("The stream restarted before the cue point was reached."));
                else if (Wrap(pcr - target) < TransportStream.PcrModulus / 2)
                    source.TrySetResult();
                else
                    continue;

                this.pending.RemoveAt(i);
            }
        }
    }

    /// <summary>
    ///     Estimates when a cue point will be reached in playout.
    /// </summary>
    /// <param name="pts">The cue point in 90 kHz ticks.</param>
    /// <param name="lead">The time to subtract from the cue point.</param>
    /// <param name="at">The estimated UTC time. It is only meaningful when the method succeeds.</param>
    /// <returns><see langword="true" /> when the position is known and the estimated time is in the future.</returns>
    public bool TryProject(long pts, TimeSpan lead, out DateTime at)
    {
        long target = Target(pts, lead);
        lock (this.@lock)
        {
            long ahead = Wrap(target - this.last);
            at = this.observed + TimeSpan.FromSeconds((double)ahead / TransportStream.PcrClockHz);
            return this.last >= 0 && ahead < TransportStream.PcrModulus / 2 && at > DateTime.UtcNow;
        }
    }

    /// <summary>
    ///     Waits until a cue point is reached in playout.
    /// </summary>
    /// <param name="pts">The cue point in 90 kHz ticks.</param>
    /// <param name="lead">The time to subtract from the cue point.</param>
    /// <param name="timeout">The time allowed beyond the expected arrival of the cue point.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that completes when the cue point is reached.</returns>
    /// <exception cref="TimeoutException">
    ///     The cue point was not reached in time, or the stream restarted first.
    /// </exception>
    public async Task WaitAsync(long pts, TimeSpan lead, TimeSpan timeout, CancellationToken cancellationToken)
    {
        TaskCompletionSource source = new(TaskCreationOptions.RunContinuationsAsynchronously);
        (long Target, TaskCompletionSource) entry = (Target(pts, lead), source);

        lock (this.@lock)
        {
            long ahead = this.last < 0
                ? 0
                : Wrap(entry.Target - this.last);
            if (ahead < TransportStream.PcrModulus / 2)
                timeout += TimeSpan.FromSeconds((double)ahead / TransportStream.PcrClockHz);
            this.pending.Add(entry);
        }

        try
        {
            await source.Task.WaitAsync(timeout, cancellationToken);
        }
        catch (TimeoutException) when (!source.Task.IsFaulted)
        {
            throw new TimeoutException($"The cue point was not reached in playout within {timeout}.");
        }
        finally
        {
            lock (this.@lock)
            {
                this.pending.Remove(entry);
            }
        }
    }

    private static long Target(long pts, TimeSpan lead) => Wrap(pts * (TransportStream.PcrClockHz / TransportStream.PtsClockHz) -
                                                                lead.Ticks *
                                                                TransportStream.PcrClockHz /
                                                                TimeSpan.TicksPerSecond);

    private static long Wrap(long value) =>
        (value % TransportStream.PcrModulus + TransportStream.PcrModulus) % TransportStream.PcrModulus;
}
