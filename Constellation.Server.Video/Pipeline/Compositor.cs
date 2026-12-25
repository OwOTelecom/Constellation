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
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading.Channels;
using Constellation.Core.Database.Entities;
using Constellation.Core.Shared.Configuration;
using SkiaSharp;
using static System.FormattableString;

namespace Constellation.Server.Video.Pipeline;

/// <summary>
///     Renders the graphics layer for FFmpeg and switches overlays while it runs.
/// </summary>
public sealed class Compositor : IDisposable
{
    /// <summary>
    ///     The FFmpeg filter instance that positions the video.
    /// </summary>
    public const string Position = "overlay@vid";
    /// <summary>
    ///     The FFmpeg filter instance that scales the video.
    /// </summary>
    public const string Scaler = "scale@vid";

    private const string Accepted = " ret:0 ";

    private static readonly SKSamplingOptions Sampling = new(SKCubicResampler.Mitchell);

    private readonly Scene blank;
    private readonly FrameClock clock;
    private readonly byte[] frame;
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly SKImageInfo info;
    private readonly ILogger logger;
    private readonly Channel<string> replies = Channel.CreateUnbounded<string>();
    private readonly Dictionary<string, Scene> scenes = [];
    private readonly TcpListener server = new(IPAddress.Loopback, 0);
    private readonly Lock state = new();
    private readonly SKSurface surface;
    private readonly VideoEncodingOptions video;

    private volatile bool closed;
    private TextWriter? console;
    private Scene from, to;
    private Scene? rendered;
    private Transition transition;
    private long written;

    /// <summary>
    ///     The video geometry for the FFmpeg filters at startup.
    /// </summary>
    public Geometry Initial => this.Expressions(this.transition);

    /// <summary>
    ///     The local URL FFmpeg reads the raw graphics frames from.
    /// </summary>
    public string Url =>
        Invariant($"tcp://127.0.0.1:{((IPEndPoint)this.server.LocalEndpoint).Port}?recv_buffer_size={this.frame.Length}");

    /// <summary>
    ///     Loads the first overlay and starts listening for FFmpeg.
    /// </summary>
    /// <param name="overlay">The overlay to start with, or <see langword="null" /> for none.</param>
    /// <param name="video">The video encoding options.</param>
    /// <param name="clock">The clock of the video output.</param>
    /// <param name="logger">The logger of the feed.</param>
    /// <exception cref="InvalidOperationException">The graphics layer could not be created.</exception>
    public Compositor((string Name, string Path)? overlay, VideoEncodingOptions video, FrameClock clock, ILogger logger)
    {
        (this.video, this.clock, this.logger) = (video, clock, logger);

        this.info       = new SKImageInfo(video.Width, video.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        this.blank      = new Scene(null, null, null, new VideoBox(0, 0, video.Width, video.Height));
        this.from       = this.to = this.Load(overlay);
        this.transition = new Transition(OverlayTransition.Cut, 0, 0, this.to.Box, this.to.Box);

        this.surface = SKSurface.Create(this.info) ??
                       throw new InvalidOperationException("The graphics layer could not be created.");
        this.frame = GC.AllocateArray<byte>(this.info.BytesSize, true);
        this.server.Start();
    }

    /// <summary>
    ///     Sets the FFmpeg console used to send filter commands.
    /// </summary>
    /// <param name="stdin">The standard input of FFmpeg.</param>
    public void Attach(TextWriter stdin) => this.console = stdin;

    /// <inheritdoc />
    public void Dispose()
    {
        this.closed = true;
        this.server.Dispose();
        this.surface.Dispose();
        foreach (Scene scene in this.scenes.Values) scene.Art?.Dispose();
    }

    /// <summary>
    ///     Handles an FFmpeg log line that belongs to the compositor.
    /// </summary>
    /// <param name="line">The log line.</param>
    /// <returns><see langword="true" /> when the line was handled and needs no logging.</returns>
    public bool Observe(string line)
    {
        bool reply = line.StartsWith("Command reply for ", StringComparison.Ordinal);
        if (reply) this.replies.Writer.TryWrite(line);
        return reply ||
               line.StartsWith("Enter command:", StringComparison.Ordinal) ||
               line.Contains("rawvideo @", StringComparison.Ordinal) &&
               line.Contains("Thread message queue blocking", StringComparison.Ordinal);
    }

    /// <summary>
    ///     Gets the PTS of an output frame.
    /// </summary>
    /// <param name="index">The index of the frame.</param>
    /// <returns>The PTS, or <see langword="null" /> when no video PTS was seen yet.</returns>
    public long? Pts(long index) => this.clock.Pts(index);

    /// <summary>
    ///     Accepts the FFmpeg connection and writes graphics frames until it closes.
    /// </summary>
    /// <param name="cancellationToken">Stops the rendering.</param>
    /// <returns>A task that completes when FFmpeg disconnects or rendering fails.</returns>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            using TcpClient client = await this.server.AcceptTcpClientAsync(cancellationToken);
            this.server.Stop();
            client.SendBufferSize = this.frame.Length;
            await using NetworkStream stream = client.GetStream();

            for (long index = 0;; index++)
            {
                this.Render(index);
                await stream.WriteAsync(this.frame, cancellationToken);
                Volatile.Write(ref this.written, index + 1);
            }
        }
        catch (Exception exception) when (exception is IOException or SocketException)
        {
            this.logger.Debug(exception, "FFmpeg closed the graphics layer");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            this.logger.Error(exception, "The graphics layer failed");
        }
        finally
        {
            this.closed = true;
        }
    }

    /// <summary>
    ///     Schedules a live switch to another overlay.
    /// </summary>
    /// <param name="overlay">The overlay to show, or <see langword="null" /> for none.</param>
    /// <param name="kind">The transition to use.</param>
    /// <param name="duration">The length of the transition. Below two frames it becomes a cut.</param>
    /// <param name="anchor">
    ///     The frame that <paramref name="offset" /> counts from, or <see langword="null" /> to switch as soon as
    ///     possible.
    /// </param>
    /// <param name="offset">The time from the anchor to the switch.</param>
    /// <returns>The frame the switch starts at, or <see langword="null" /> when it could not be made live.</returns>
    /// <remarks>A requested frame that is too early is moved to the earliest possible one.</remarks>
    public async Task<long?> SwitchAsync
        ((string Name, string Path)? overlay, OverlayTransition kind, TimeSpan duration, long? anchor, TimeSpan offset)
    {
        await this.gate.WaitAsync();
        try
        {
            if (overlay?.Path == this.to.Path) return Math.Max(this.transition.Start, Volatile.Read(ref this.written));

            Scene source = this.to, target = this.Load(overlay);
            int frames = kind == OverlayTransition.Cut
                ? 0
                : (int)Math.Round(duration.TotalSeconds * this.clock.Rate);
            if (frames < 2) (kind, frames) = (OverlayTransition.Cut, 0);

            bool moves = source.Box != target.Box;
            if (!await this.ReachAsync(this.transition.End +
                                       (moves
                                           ? this.Frames(TimeSpan.FromSeconds(1))
                                           : 0))) return null;

            long earliest = Volatile.Read(ref this.written) +
                            (moves
                                ? this.Frames(TimeSpan.FromMilliseconds(600))
                                : 2);
            long requested = anchor + (long)Math.Round(offset.TotalSeconds * this.clock.Rate) ?? earliest;
            Transition next = new(kind, Math.Max(earliest, requested), frames, source.Box, target.Box);
            lock (this.state)
            {
                (this.from, this.to, this.transition) = (source, target, next);
            }

            if (moves && !await this.SendAsync(this.Commands(next))) return null;

            this.logger.Information("Switching overlay {From} to {To} ({Transition}, {Frames} frames) at frame {Frame}",
                source.Name ?? "none", target.Name ?? "none", kind, frames, next.Start);
            return next.Start;
        }
        catch (Exception exception) when (exception is InvalidOperationException or InvalidDataException)
        {
            this.logger.Warning(exception, "Could not switch the overlay live:");
            return null;
        }
        finally
        {
            this.gate.Release();
        }
    }

    private Command[] Commands(Transition next)
    {
        Geometry geometry = this.Expressions(next);
        (VideoBox a, VideoBox b) = (next.From, next.To);
        List<Command> commands = [];
        if ((a.Width, a.Height) != (b.Width, b.Height))
            commands.AddRange([new Command(Scaler, "w", geometry.Width), new Command(Scaler, "h", geometry.Height)]);
        if ((a.X, a.Width) != (b.X, b.Width)) commands.Add(new Command(Position, "x", geometry.X));
        if ((a.Y, a.Height) != (b.Y, b.Height)) commands.Add(new Command(Position, "y", geometry.Y));
        return [.. commands];
    }

    private void Draw(Scene scene, byte alpha, SKBlendMode mode)
    {
        if (scene.Art is null || alpha == 0) return;

        using SKPaint paint = new();
        paint.Color     = SKColors.White.WithAlpha(alpha);
        paint.BlendMode = mode;
        this.surface.Canvas.DrawImage(scene.Art, 0, 0, SKSamplingOptions.Default, paint);
    }

    private Geometry Expressions(Transition next)
    {
        string index = Invariant($"round(t*{this.clock.Rate:R})");
        string progress = next.Kind == OverlayTransition.Move
            ? Invariant($"st(0,clip(({index}-{next.Start})/{next.Frames},0,1));st(0,ld(0)*ld(0)*(3-2*ld(0)));")
            : Invariant($"st(0,gte({index},{next.Shift}));");
        string width = Lerp(next.From.Width, next.To.Width), height = Lerp(next.From.Height, next.To.Height);
        string size = $"{progress}st(1,{width});st(2,{height});";
        string aspect = Invariant($"({this.video.AspectRatio.Replace(':', '/')})*{this.video.Height}/{this.video.Width}");
        (string w, string h) = this.video.ScaleMode switch
        {
            ScaleMode.Letterbox => ($"trunc(ld(1)*min(1,dar*ld(2)/({aspect}*ld(1)))/2)*2",
                $"trunc(ld(2)*min(1,{aspect}*ld(1)/(dar*ld(2)))/2)*2"),
            ScaleMode.Crop => ($"ceil(ld(1)*max(1,dar*ld(2)/({aspect}*ld(1)))/2)*2",
                $"ceil(ld(2)*max(1,{aspect}*ld(1)/(dar*ld(2)))/2)*2"),
            ScaleMode.Stretch => ("ld(1)", "ld(2)"),
            _ => throw new InvalidOperationException($"Unsupported scale mode {this.video.ScaleMode}."),
        };

        return new Geometry(size + w, size + h,
            $"{progress}st(1,{Lerp(next.From.X, next.To.X)});st(2,{width});ld(1)+(ld(2)-w)/2",
            $"{progress}st(1,{Lerp(next.From.Y, next.To.Y)});st(2,{height});ld(1)+(ld(2)-h)/2");

        static string Lerp(int a, int b) => a == b
            ? Invariant($"{a}")
            : Invariant($"trunc(({a}+{b - a}*ld(0))/2)*2");
    }

    private int Frames(TimeSpan span) => (int)Math.Ceiling(span.TotalSeconds * this.clock.Rate);

    private Scene Load((string Name, string Path)? overlay)
    {
        if (overlay is not var (name, path)) return this.blank;
        if (this.scenes.TryGetValue(path, out Scene? scene)) return scene;

        (int width, int height) = (this.video.Width, this.video.Height);
        VideoBox box = OverlayImage.Box(name, path, this.video.Overlay.Window, width, height);
        using SKBitmap source = SKBitmap.Decode(path) ??
                                throw new InvalidDataException($"Overlay image '{name}' could not be read.");
        using SKBitmap? scaled = source.Width == width && source.Height == height
            ? null
            : source.Resize(this.info, Sampling) ??
              throw new InvalidDataException($"Overlay image '{name}' could not be scaled.");
        return this.scenes[path] = new Scene(name, path, SKImage.FromBitmap(scaled ?? source), box);
    }

    private async Task<bool> ReachAsync(long index)
    {
        long started = Stopwatch.GetTimestamp();
        TimeSpan allowed = TimeSpan.FromSeconds(10) + this.clock.Span(Math.Max(0, index - Volatile.Read(ref this.written)));
        while (Volatile.Read(ref this.written) < index)
        {
            if (this.closed || Stopwatch.GetElapsedTime(started) > allowed)
            {
                this.logger.Warning("The graphics layer did not reach frame {Frame}", index);
                return false;
            }

            await Task.Delay(20);
        }

        return true;
    }

    private void Render(long index)
    {
        lock (this.state)
        {
            Transition current = this.transition;
            Scene? still = index < current.Start
                ? this.from
                : index >= current.End
                    ? this.to
                    : null;
            if (still is not null && ReferenceEquals(still, this.rendered)) return;

            VideoBox box = still?.Box ?? current.BoxAt(index);
            byte mix = still is null
                ? (byte)Math.Round(current.Ramp(index) * byte.MaxValue)
                : byte.MinValue;
            SKCanvas canvas = this.surface.Canvas;
            canvas.Clear(SKColors.Transparent);
            if (box != this.blank.Box)
            {
                canvas.Save();
                canvas.ClipRect(SKRect.Create(box.X, box.Y, box.Width, box.Height), SKClipOperation.Difference);
                canvas.Clear(SKColors.Black);
                canvas.Restore();
            }

            canvas.SaveLayer();
            this.Draw(still ?? this.from, (byte)(byte.MaxValue - mix), SKBlendMode.SrcOver);
            this.Draw(this.to, mix, SKBlendMode.Plus);
            canvas.Restore();

            if (!this.surface.ReadPixels(this.info.WithAlphaType(SKAlphaType.Unpremul),
                    Marshal.UnsafeAddrOfPinnedArrayElement(this.frame, 0), this.info.RowBytes, 0, 0))
                throw new InvalidOperationException("The graphics layer could not be read.");

            this.rendered = still;
        }
    }

    private async Task<bool> SendAsync(Command[] commands)
    {
        if (commands.Any(command => command.Expression.Length > 255))
        {
            this.logger.Warning("The overlay commands '{Command}' are too long for FFmpeg", string.Join(", ", commands));
            return false;
        }

        while (this.replies.Reader.TryRead(out _))
        { }

        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(2));
        string? answer = null;
        try
        {
            if (this.console is not { } stdin) return false;

            await stdin.WriteAsync(string.Concat(commands.Select(command => $"c{command}\n")).AsMemory(), timeout.Token);
            await stdin.FlushAsync(timeout.Token);
            foreach (Command _ in commands)
                if (!(answer = await this.replies.Reader.ReadAsync(timeout.Token)).Contains(Accepted, StringComparison.Ordinal))
                    break;
        }
        catch (Exception exception) when (exception is IOException or ObjectDisposedException or OperationCanceledException)
        {
            answer = null;
        }

        if (answer?.Contains(Accepted, StringComparison.Ordinal) == true) return true;

        this.logger.Warning("FFmpeg did not accept overlay command '{Command}': {Reply}",
            string.Join(", ", commands), answer ?? "no reply");
        return false;
    }

    /// <summary>
    ///     The FFmpeg expressions that scale and position the video.
    /// </summary>
    /// <param name="Width">The width expression.</param>
    /// <param name="Height">The height expression.</param>
    /// <param name="X">The horizontal position expression.</param>
    /// <param name="Y">The vertical position expression.</param>
    public readonly record struct Geometry(string Width, string Height, string X, string Y);

    private readonly record struct Command(string Target, string Name, string Expression)
    {
        public override string ToString() => $"{this.Target} -1 {this.Name} {this.Expression}";
    }

    private sealed record Scene(string? Name, string? Path, SKImage? Art, VideoBox Box);

    private readonly record struct Transition(OverlayTransition Kind, long Start, int Frames, VideoBox From, VideoBox To)
    {
        public long End => this.Start + this.Frames;

        public long Shift => this.Kind == OverlayTransition.Fade
            ? this.Start + this.Frames / 2
            : this.Start;

        public VideoBox BoxAt(long index)
        {
            double progress = this.Kind == OverlayTransition.Move
                ? this.Ramp(index)
                : Convert.ToDouble(index >= this.Shift);
            return new VideoBox(Lerp(this.From.X, this.To.X), Lerp(this.From.Y, this.To.Y),
                Lerp(this.From.Width, this.To.Width), Lerp(this.From.Height, this.To.Height));

            int Lerp(int a, int b) => a == b
                ? a
                : (int)(Math.Truncate((a + (b - a) * progress) / 2) * 2);
        }

        public double Ramp(long index)
        {
            double progress = Math.Clamp((index - this.Start) / (double)this.Frames, 0, 1);
            return progress * progress * (3 - 2 * progress);
        }
    }
}
