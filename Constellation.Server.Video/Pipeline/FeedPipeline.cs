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

using System.ComponentModel;
using System.Diagnostics;
using Constellation.Core.Shared;
using Constellation.Core.Shared.Configuration;
using Constellation.Server.Video.Feeds;
using Constellation.Server.Video.Workflows;

namespace Constellation.Server.Video.Pipeline;

/// <summary>
///     Runs FFmpeg for a feed and restarts it when it ends.
/// </summary>
/// <param name="feed">The feed to stream.</param>
/// <param name="ffmpegPath">The path of the FFmpeg executable.</param>
/// <param name="broadcaster">Receives the transport stream.</param>
/// <param name="runner">Runs the cue workflows.</param>
/// <param name="logger">The logger of the feed.</param>
public sealed class FeedPipeline
(
    FeedContext feed,
    string ffmpegPath,
    TransportStreamBroadcaster broadcaster,
    WorkflowRunner runner,
    ILogger logger
)
{
    private string? lastLog;

    /// <summary>
    ///     Streams the feed until it is stopped.
    /// </summary>
    /// <param name="stoppingToken">Stops the feed.</param>
    /// <returns>A task that completes when the feed has stopped.</returns>
    public async Task RunAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            CancellationToken restart = feed.RestartToken;
            FeedSettings current = feed.Settings;
            using CancellationTokenSource run = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, restart);

            try
            {
                await this.RunAsync(current, run.Token);
            }
            catch (OperationCanceledException) when (run.IsCancellationRequested)
            {
                if (stoppingToken.IsCancellationRequested) break;

                feed.Status = "Restarting";
                continue;
            }
            catch (Exception exception)
            {
                feed.Status = exception.Message;
                logger.Error(exception, "FFmpeg pipeline failed, restarting in {Delay}", current.RestartDelay);
            }
            finally
            {
                feed.Running = false;
            }

            await Task.Delay(current.RestartDelay, run.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        feed.Status = "Stopped";
    }

    private async Task ComposeAsync(Compositor compositor, Process process, CancellationToken cancellationToken)
    {
        await compositor.RunAsync(cancellationToken);
        this.Kill(process);
    }

    private Compositor CreateCompositor((string Name, string Path)? overlay, FeedSettings current, FrameClock clock)
    {
        try
        {
            return new Compositor(overlay, current.Video, clock, logger);
        }
        catch (Exception exception) when (overlay is not null && exception is InvalidOperationException or InvalidDataException)
        {
            logger.Error(exception, "Could not load overlay {Overlay}, streaming without it", overlay.Value.Name);
            return new Compositor(null, current.Video, clock, logger);
        }
    }

    private CueDetector? CreateCueDetector(FeedSettings current, FrameClock clock)
    {
        if (!current.CueDetection.Enabled) return null;

        try
        {
            return new CueDetector(current.CueDetection, clock, runner, logger);
        }
        catch (Exception exception)
        {
            logger.Error(exception, "Could not start cue detection, streaming without it");
            return null;
        }
    }

    private async Task ForwardLogAsync(StreamReader reader, Compositor? compositor, CancellationToken cancellationToken)
    {
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
            if (line.Length > 0 && compositor?.Observe(line) != true)
            {
                this.lastLog = line;
                logger.Information("[ffmpeg] {Line}", line);
            }
    }

    private void Kill(Process process)
    {
        try
        {
            if (!process.HasExited) process.Kill(true);
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception or AggregateException)
        {
            logger.Debug(exception, "Could not kill FFmpeg");
        }
    }

    private async Task PumpAsync
    (
        Stream stream,
        FeedSettings current,
        CancellationTokenSource stall,
        FrameClock clock,
        TransportStreamPacer? pacer,
        CancellationToken cancellationToken
    )
    {
        int chunkSize = current.PacketsPerChunk * TransportStream.PacketSize;

        while (true)
        {
            byte[] chunk = new byte[chunkSize];

            stall.CancelAfter(current.StallTimeout);
            int read = await stream.ReadAtLeastAsync(chunk, chunkSize, false, cancellationToken);
            stall.CancelAfter(Timeout.InfiniteTimeSpan);

            if (read < chunkSize) return;

            clock.Observe(chunk);
            if (pacer is null) broadcaster.Publish(chunk);
            else await pacer.EnqueueAsync(chunk, cancellationToken);
        }
    }

    private async Task PumpPacedAsync
    (
        Stream output,
        FeedSettings current,
        CancellationTokenSource stall,
        FrameClock clock,
        CancellationToken cancellationToken
    )
    {
        TransportStreamPacer pacer = new(current.Pacing, broadcaster, logger);
        using CancellationTokenSource playoutCancellation =
            CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task playout = pacer.RunAsync(playoutCancellation.Token);

        try
        {
            await this.PumpAsync(output, current, stall, clock, pacer, cancellationToken);
        }
        catch
        {
            await playoutCancellation.CancelAsync();
            await playout.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

            if (playout.IsFaulted) await playout;
            throw;
        }
        finally
        {
            pacer.Complete();
        }

        await playout;
    }

    private async Task RunAsync(FeedSettings current, CancellationToken cancellationToken)
    {
        FrameClock clock = new(current);
        using CueDetector? detector = this.CreateCueDetector(current, clock);
        FeedAutomation automation = feed.Automation;
        using Compositor? compositor = feed.Composited(automation)
            ? this.CreateCompositor(feed.OverlayIn(automation), current, clock)
            : null;

        ProcessStartInfo startInfo = new(ffmpegPath, FfmpegArgumentBuilder.Build(current, detector?.Url, compositor))
        {
            RedirectStandardInput  = compositor is not null,
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            UseShellExecute        = false,
            CreateNoWindow         = true,
        };

        logger.Debug("Starting FFmpeg: {Path} {Arguments}", ffmpegPath, new CommandLine(startInfo));

        using CancellationTokenSource stall = new();
        using CancellationTokenSource sideCancellation =
            CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task stderr = Task.CompletedTask;
        Task cue = Task.CompletedTask;
        Task graphics = Task.CompletedTask;
        using Process process = Process.Start(startInfo) ??
                                throw new InvalidOperationException("FFmpeg could not be started.");

        try
        {
            await using CancellationTokenRegistration stallKill =
                stall.Token.Register(state => this.Kill((Process)state!), process);
            (feed.Running, feed.Status, this.lastLog) = (true, "Streaming", null);
            compositor?.Attach(process.StandardInput);
            feed.AttachCompositor(compositor, automation);
            stderr = this.ForwardLogAsync(process.StandardError, compositor, cancellationToken);
            cue    = detector?.RunAsync(sideCancellation.Token) ?? Task.CompletedTask;
            if (compositor is not null) graphics = this.ComposeAsync(compositor, process, sideCancellation.Token);

            Stream output = process.StandardOutput.BaseStream;

            if (current.Pacing.Enabled)
                await this.PumpPacedAsync(output, current, stall, clock, cancellationToken);
            else
                await this.PumpAsync(output, current, stall, clock, null, cancellationToken);

            if (stall.IsCancellationRequested)
                throw new IOException($"FFmpeg produced no output for {current.StallTimeout} and was killed.");

            await process.WaitForExitAsync(cancellationToken);
        }
        finally
        {
            feed.AttachCompositor(null);
            this.Kill(process);
            await sideCancellation.CancelAsync();
            await Task.WhenAll(stderr, cue, graphics).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        feed.Status = $"FFmpeg exited with code {process.ExitCode}{(this.lastLog is null ? "" : $": {this.lastLog}")}";
        logger.Warning("FFmpeg exited with code {ExitCode}, restarting in {Delay}", process.ExitCode, current.RestartDelay);
    }

    private static string Quote(string argument) => argument.Contains(' ')
        ? $"\"{argument}\""
        : argument;

    private readonly record struct CommandLine(ProcessStartInfo StartInfo)
    {
        public override string ToString() => string.Join(' ', this.StartInfo.ArgumentList.Select(Quote));
    }
}
