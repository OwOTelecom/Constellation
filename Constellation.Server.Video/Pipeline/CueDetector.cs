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

using System.Net;
using System.Net.Sockets;
using Constellation.Core.Shared.Configuration;
using Constellation.Server.Video.Detection;
using Constellation.Server.Video.Workflows;
using SkiaSharp;

namespace Constellation.Server.Video.Pipeline;

/// <summary>
///     Looks for the cue in decoded frames during the scheduled windows.
/// </summary>
/// <param name="cue">The cue detection options.</param>
/// <param name="clock">The clock of the video output.</param>
/// <param name="runner">Runs the cue workflows.</param>
/// <param name="logger">The logger of the feed.</param>
internal sealed class CueDetector
(
    CueDetectionOptions cue,
    FrameClock clock,
    WorkflowRunner runner,
    ILogger logger
) : IDisposable
{
    private readonly FrameMatcher matcher = CreateMatcher(cue);

    private readonly TcpListener server = StartListener();

    private DateTime window = DateTime.MinValue;

    /// <summary>
    ///     The local URL FFmpeg writes the raw RGB24 frames to.
    /// </summary>
    public string Url => $"tcp://127.0.0.1:{((IPEndPoint)this.server.LocalEndpoint).Port}";

    /// <inheritdoc />
    public void Dispose() => this.server.Dispose();

    /// <summary>
    ///     Accepts the FFmpeg connection and analyzes frames until it closes.
    /// </summary>
    /// <param name="cancellationToken">Stops the detection.</param>
    /// <returns>A task that completes when the frames end or detection fails.</returns>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            using TcpClient client = await this.server.AcceptTcpClientAsync(cancellationToken);
            this.server.Stop();
            await using NetworkStream stream = client.GetStream();
            byte[] frame = new byte[this.matcher.FrameSize];

            for (long index = 0;
                 await stream.ReadAtLeastAsync(frame, frame.Length, false, cancellationToken) == frame.Length;
                 index++)
                this.Analyse(frame, index);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.Error(exception, "Cue detection failed");
        }
    }

    private void Analyse(byte[] frame, long index)
    {
        DateTime now = DateTime.Now;
        long cycles = (long)Math.Floor((double)(now.TimeOfDay - cue.At).Ticks / cue.Every.Ticks);
        DateTime start = now.Date + cue.At + cue.Every * cycles;

        if (now - start >= cue.Length)
        {
            this.EndWindow();
            return;
        }

        if (start != this.window)
        {
            if (this.window != DateTime.MinValue) this.EndWindow();
            this.window = start;

            _ = runner.OpenCueWindowAsync(start);
        }

        if (runner.Cued || this.matcher.Push(frame, index) is not { } first) return;

        if (clock.Pts(first) is not { } pts)
        {
            logger.Warning("Ignoring cue: no video PTS seen yet");
            return;
        }

        logger.Information("Cue detected {Frames} frames ago (score {Score:F1}), PTS {Pts}", index - first,
            this.matcher.BestScore, pts);
        _ = runner.CueAsync(pts, first, clock.Span(index - first));
    }

    private void EndWindow()
    {
        bool detected = this.matcher.Detected || runner.Cued;
        if (this.window != DateTime.MinValue)
        {
            if (!detected)
                logger.Information("No cue in the window from {Start:T} (best score {Score:F1})", this.window,
                    this.matcher.BestScore);
            this.matcher.Reset();
            this.window = DateTime.MinValue;
        }

        _ = runner.CloseCueWindowAsync(detected);
    }

    private static FrameMatcher CreateMatcher(CueDetectionOptions cue)
    {
        using SKBitmap source = SKBitmap.Decode(cue.Reference!) ??
                                throw new InvalidDataException("The cue reference image could not be read.");
        using SKBitmap scaled = source.Resize(
                                    new SKImageInfo(cue.Width, cue.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul),
                                    new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear)) ??
                                throw new InvalidDataException("The cue reference image could not be scaled.");

        ReadOnlySpan<byte> rgba = scaled.GetPixelSpan();
        byte[] rgb = new byte[cue.Width * cue.Height * FrameProfile.BytesPerPixel];
        byte[] mask = new byte[cue.Width * cue.Height];
        for (int y = 0, p = 0; y < cue.Height; y++)
        for (int x = 0, i = y * scaled.RowBytes; x < cue.Width; x++, i += OverlayImage.RgbaBytesPerPixel, p++)
        {
            rgba.Slice(i, FrameProfile.BytesPerPixel).CopyTo(rgb.AsSpan(p * FrameProfile.BytesPerPixel));
            mask[p] = Convert.ToByte(rgba[i + OverlayImage.RgbaAlphaOffset] >= 128);
        }

        FrameProfile? leave = cue.Leave.Length == 0
            ? null
            : Profile(cue.Leave);

        return new FrameMatcher(Profile(cue.Hold), leave, cue.Threshold, cue.Frames);

        FrameProfile Profile(FrameRegion[] regions) => new(cue.Width, cue.Height, rgb, regions, mask);
    }

    private static TcpListener StartListener()
    {
        TcpListener listener = new(IPAddress.Loopback, 0);
        listener.Start();
        return listener;
    }
}
