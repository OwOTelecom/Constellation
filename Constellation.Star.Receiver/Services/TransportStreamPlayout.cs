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
using System.Runtime.InteropServices;
using System.Threading.Channels;
using Constellation.Core.Shared;
using Constellation.Core.Shared.Configuration;

namespace Constellation.Star.Receiver.Services;

/// <summary>
///     Emits chunks from a dedicated thread at the rate set by the stream clock.
/// </summary>
internal sealed partial class TransportStreamPlayout : IDisposable
{
    private const double EmitTolerance = 0.0005;

    private static readonly ILogger Log = Serilog.Log.ForContext<TransportStreamPlayout>();

    private static int highResolutionTimer;

    private readonly CueClock clock;
    private readonly double delay;
    private readonly double discontinuityThreshold;
    private readonly SlidingMinimum earliestArrival = new();
    private readonly TransportStreamEmitter emitter;
    private readonly double maxSlew;
    private readonly Channel<(byte[] Chunk, long Arrival)> queue;
    private readonly CancellationTokenSource stopping = new();
    private readonly Thread thread;

    private double bytesPerSecond;
    private long bytesSincePcr;
    private bool haveOffset;
    private bool haveRate;
    private long lastPcr;
    private double lastPcrArrival;
    private double lastPcrTime;
    private double offset;

    /// <summary>
    ///     Starts the playout thread.
    /// </summary>
    /// <param name="options">The playout settings.</param>
    /// <param name="emitter">The output for played chunks, which is not disposed by this instance.</param>
    /// <param name="clock">The clock updated with each played program clock reference.</param>
    public TransportStreamPlayout(PlayoutOptions options, TransportStreamEmitter emitter, CueClock clock)
    {
        this.emitter                = emitter;
        this.clock                  = clock;
        this.delay                  = options.Delay.TotalSeconds;
        this.maxSlew                = options.MaxSlewPpm / 1e6;
        this.discontinuityThreshold = Math.Max(1, 2 * this.delay);
        this.queue = Channel.CreateBounded<(byte[] Chunk, long Arrival)>(new BoundedChannelOptions(options.BufferChunks)
        {
            FullMode     = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = true,
        });

        EnableHighResolutionTimer();

        this.thread = new Thread(this.Run)
        {
            IsBackground = true,
            Name         = "Transport stream playout",
            Priority     = ThreadPriority.AboveNormal,
        };
        this.thread.Start();
    }

    /// <summary>
    ///     Stops the playout thread and discards the queued chunks.
    /// </summary>
    public void Dispose()
    {
        this.stopping.Cancel();
        this.queue.Writer.TryComplete();
        this.thread.Join();
        this.stopping.Dispose();
    }

    /// <summary>
    ///     Queues a chunk for playout, waiting while the queue is full.
    /// </summary>
    /// <param name="chunk">The transport stream data.</param>
    /// <param name="cancellationToken">Cancels the wait for space.</param>
    /// <returns>A task that completes when the chunk is queued.</returns>
    public ValueTask EnqueueAsync(byte[] chunk, CancellationToken cancellationToken) =>
        this.queue.Writer.WriteAsync((chunk, Stopwatch.GetTimestamp()), cancellationToken);

    private double Extrapolate(long bytes) => this.haveRate
        ? this.lastPcrTime + bytes / this.bytesPerSecond
        : this.lastPcrTime;

    private void Play(byte[] chunk, double arrival, CancellationToken token)
    {
        bool hasPcr = TransportStream.TryReadPcr(chunk, out long pcr, out int pcrOffset);
        double due = hasPcr
            ? this.ScheduleWithPcr(chunk.Length, pcr, pcrOffset, arrival)
            : this.ScheduleWithoutPcr(chunk.Length);
        if (!WaitUntil(due, token)) return;

        this.emitter.Write(chunk);
        if (hasPcr) this.clock.Observe(pcr);
    }

    private void Run()
    {
        CancellationToken token = this.stopping.Token;
        ChannelReader<(byte[] Chunk, long Arrival)> reader = this.queue.Reader;

        try
        {
            while (WaitToRead(reader, token))
            while (!token.IsCancellationRequested && reader.TryRead(out (byte[] Chunk, long Arrival) item))
                this.Play(item.Chunk, Seconds(item.Arrival), token);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        { }
        catch (Exception exception)
        {
            this.queue.Writer.TryComplete(exception);
        }
    }

    private double ScheduleWithoutPcr(int length)
    {
        if (!this.haveOffset) return 0;

        double time = this.Extrapolate(this.bytesSincePcr);
        this.bytesSincePcr += length;

        return time + this.offset;
    }

    private double ScheduleWithPcr(int length, long pcr, int pcrOffset, double arrival)
    {
        double time = 0;
        double sinceLastPcr = arrival - this.lastPcrArrival;

        if (this.haveOffset)
        {
            long ticks = (pcr - this.lastPcr + TransportStream.PcrModulus) % TransportStream.PcrModulus;
            double elapsed = ticks / (double)TransportStream.PcrClockHz;

            if (ticks > TransportStream.PcrModulus / 2 || Math.Abs(elapsed - sinceLastPcr) > this.discontinuityThreshold)
            {
                time = this.Extrapolate(this.bytesSincePcr + pcrOffset);

                this.haveRate   = false;
                this.haveOffset = false;
                this.earliestArrival.Reset();
                Log.Information("Playout re-synchronised (PCR discontinuity)");
            }
            else
            {
                time = this.lastPcrTime + elapsed;
                if (ticks > 0)
                {
                    this.bytesPerSecond = (this.bytesSincePcr + pcrOffset) / elapsed;
                    this.haveRate       = true;
                }
            }
        }

        this.lastPcr        = pcr;
        this.lastPcrTime    = time;
        this.lastPcrArrival = arrival;
        this.bytesSincePcr  = length - pcrOffset;

        if (this.haveRate) time -= pcrOffset / this.bytesPerSecond;
        this.UpdateClock(time, arrival, sinceLastPcr);

        return time + this.offset;
    }

    private void UpdateClock(double time, double arrival, double sinceLastPcr)
    {
        this.earliestArrival.Add(arrival, arrival - time);

        double target = this.earliestArrival.Minimum + this.delay;
        double difference = target - this.offset;

        if (!this.haveOffset)
        {
            this.offset     = target;
            this.haveOffset = true;
        }
        else if (Math.Abs(difference) > this.delay)
        {
            Log.Information("Playout re-synchronised (clock moved {Difference:F0} ms)", difference * 1000);
            this.offset = target;
        }
        else
        {
            double step = this.maxSlew * Math.Max(0, sinceLastPcr);
            this.offset += Math.Clamp(difference, -step, step);
        }
    }

    private static void EnableHighResolutionTimer()
    {
        if (!OperatingSystem.IsWindows() || Interlocked.Exchange(ref highResolutionTimer, 1) != 0) return;

        try
        {
            _ = timeBeginPeriod(1);
        }
        catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException)
        { }
    }

    private static double Seconds(long timestamp) => (double)timestamp / Stopwatch.Frequency;

    private static bool WaitToRead(ChannelReader<(byte[] Chunk, long Arrival)> reader, CancellationToken token) =>
        reader.WaitToReadAsync(token).AsTask().GetAwaiter().GetResult();

    private static bool WaitUntil(double due, CancellationToken token)
    {
        while (true)
        {
            double remaining = due - Seconds(Stopwatch.GetTimestamp());
            if (remaining <= EmitTolerance) return !token.IsCancellationRequested;

            if (token.WaitHandle.WaitOne(Math.Max(1, (int)((remaining - EmitTolerance) * 1000)))) return false;
        }
    }

    [LibraryImport("winmm.dll")]
    private static partial uint timeBeginPeriod(uint period);

    private sealed class SlidingMinimum
    {
        private const int BucketCount = 8;

        private readonly double[] buckets = new double[BucketCount];

        private long currentBucket = long.MinValue;

        public double Minimum => this.buckets.Min();

        public void Add(double time, double sample)
        {
            long bucket = (long)Math.Floor(time / 0.5);
            if (this.currentBucket == long.MinValue || bucket < this.currentBucket || bucket - this.currentBucket >= BucketCount)
                Array.Fill(this.buckets, double.MaxValue);
            else
                for (long b = this.currentBucket + 1; b <= bucket; b++)
                    this.buckets[b % BucketCount] = double.MaxValue;

            this.currentBucket                 = bucket;
            this.buckets[bucket % BucketCount] = Math.Min(this.buckets[bucket % BucketCount], sample);
        }

        public void Reset() => this.currentBucket = long.MinValue;
    }
}
