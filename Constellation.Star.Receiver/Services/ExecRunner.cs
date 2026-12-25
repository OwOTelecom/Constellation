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
using System.Globalization;
using Constellation.Core.Shared;
using Constellation.Core.Shared.Configuration;
using Microsoft.Extensions.Options;

namespace Constellation.Star.Receiver.Services;

/// <summary>
///     Verifies signed commands and runs them one at a time.
/// </summary>
/// <param name="options">The receiver options, read again for each command.</param>
public sealed class ExecRunner(IOptionsMonitor<ReceiverOptions> options)
{
    private const int MaxReportedOutputLength = 64 * 1024;
    private const string StartTimeToken = "{StartTime}";

    private static readonly ILogger Log = Serilog.Log.ForContext<ExecRunner>();

    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly Lock nonceLock = new();
    private readonly Dictionary<string, long> seenNonces = [];

    /// <summary>
    ///     Runs a command, first waiting for its cue point when it has one.
    /// </summary>
    /// <param name="request">The signed command.</param>
    /// <param name="key">The key used to verify the signature.</param>
    /// <param name="clock">The playout clock used to resolve the cue point.</param>
    /// <param name="cancellationToken">Cancels waiting and kills the running process.</param>
    /// <returns>The result of the command. Rejected requests and missed cues return a failed result.</returns>
    /// <remarks>A command with a <c>{StartTime}</c> token runs early when its cue time can be estimated.</remarks>
    public async Task<ExecResult> RunAsync(ExecRequest request, string key, CueClock clock, CancellationToken cancellationToken)
    {
        long received = Stopwatch.GetTimestamp();
        ExecOptions exec = options.CurrentValue.Exec;
        string command = request.Command;

        DateTimeOffset now = DateTimeOffset.UtcNow;
        if (!HubAuth.VerifyExec(key, request, now))
            return Reject(command,
                $"invalid or expired signature, sent {(now.ToUnixTimeMilliseconds() - request.Timestamp) / 1000}s ago");
        if (!this.TryUseNonce(request, now)) return Reject(command, "replayed request");
        if (!exec.Enabled) return Reject(command, "exec is disabled on this receiver");
        if (string.IsNullOrWhiteSpace(command)) return ExecResult.Failed("The command is empty.");

        if (!File.Exists(exec.ExecutablePath))
        {
            Log.Error("Could not run exec {Command}: {Path} does not exist", command, exec.ExecutablePath);
            return ExecResult.Failed($"{exec.ExecutablePath} does not exist.");
        }

        (DateTime? start, string? missed) = await AwaitCueAsync(request, exec, clock, cancellationToken);
        if (missed is not null) return ExecResult.Failed(missed);

        await this.gate.WaitAsync(cancellationToken);
        try
        {
            DateTime sender = DateTimeOffset.FromUnixTimeMilliseconds(request.Timestamp).UtcDateTime +
                              Stopwatch.GetElapsedTime(received);
            string expanded = Expand(exec, command, start, sender);
            ExecResult result = await RunProcessAsync(exec, expanded, request.Async, cancellationToken);
            result.Command = expanded;
            return result;
        }
        finally
        {
            this.gate.Release();
        }
    }

    private bool TryUseNonce(ExecRequest request, DateTimeOffset now)
    {
        long expired = now.ToUnixTimeSeconds() - (long)HubAuth.MaxClockSkew.TotalSeconds;

        lock (this.nonceLock)
        {
            foreach ((string nonce, long timestamp) in this.seenNonces)
                if (timestamp < expired)
                    this.seenNonces.Remove(nonce);

            return this.seenNonces.TryAdd(request.Nonce, request.Timestamp / 1000);
        }
    }

    private static async Task<(DateTime? Start, string? Error)> AwaitCueAsync
        (ExecRequest request, ExecOptions exec, CueClock clock, CancellationToken cancellationToken)
    {
        if (request.Pts is not { } pts) return (null, null);
        if (request.Command.Contains(StartTimeToken, StringComparison.Ordinal) &&
            clock.TryProject(pts, exec.CueLead, out DateTime at))
            return (at, null);

        try
        {
            await clock.WaitAsync(pts, exec.CueLead, exec.Timeout, cancellationToken);
            return (null, null);
        }
        catch (TimeoutException exception)
        {
            Log.Warning(exception, "Exec {Command} missed its cue", request.Command);
            return (null, exception.Message);
        }
    }

    private static string Expand(ExecOptions exec, string command, DateTime? start, DateTime sender)
    {
        DateTime at = start ?? DateTime.UtcNow;
        long frame = (long)(at.Ticks % TimeSpan.TicksPerSecond * exec.StartTimeFrameRate / TimeSpan.TicksPerSecond);
        string startTime = $"{at.ToString(exec.StartTimeFormat, CultureInfo.InvariantCulture)}:{frame:D2}";

        return command
            .Replace(StartTimeToken, startTime, StringComparison.Ordinal)
            .Replace("{Now}", sender.ToString(exec.NowFormat, CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    private static void Kill(Process process)
    {
        try
        {
            process.Kill(true);
        }
        catch (InvalidOperationException)
        { }
        catch (Exception exception) when (exception is Win32Exception or AggregateException)
        {
            Log.Error(exception, "Could not kill exec.exe");
        }
    }

    private static ExecResult Reject(string command, string reason)
    {
        Log.Warning("Rejected exec {Command}: {Reason}", command, reason);
        return ExecResult.Failed($"Rejected: {reason}.");
    }

    private static async Task<ExecResult> RunProcessAsync
        (ExecOptions exec, string command, bool async, CancellationToken cancellationToken)
    {
        Log.Information("Running exec{Mode}: {Command}", async
            ? " asynchronously"
            : "", command);
        using Process process = new();
        process.StartInfo = new ProcessStartInfo(exec.ExecutablePath, [
            .. exec.Arguments, .. async
                ? ["-async"]
                : Array.Empty<string>(),
            command,
        ])
        {
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            UseShellExecute        = false,
            CreateNoWindow         = true,
            WorkingDirectory       = Path.GetDirectoryName(exec.ExecutablePath) ?? "",
        };

        try
        {
            process.Start();
        }
        catch (Exception exception)
        {
            Log.Error(exception, "Could not start {Path}", exec.ExecutablePath);
            return ExecResult.Failed($"Failed to start {exec.ExecutablePath}: {exception.Message}");
        }

        Task<string> standardOutput = process.StandardOutput.ReadToEndAsync(cancellationToken);
        Task<string> standardError = process.StandardError.ReadToEndAsync(cancellationToken);

        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(exec.Timeout);
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            Kill(process);

            string reason = cancellationToken.IsCancellationRequested
                ? "the connection to the server closed"
                : $"it did not finish within {exec.Timeout}";
            Log.Warning("Exec {Command} was killed: {Reason}", command, reason);
            return ExecResult.Failed($"exec.exe was killed because {reason}.");
        }

        int exitCode = process.ExitCode;
        try
        {
            await Task.WhenAll(standardOutput, standardError).WaitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            Log.Warning("Exec {Command} exited with code {ExitCode}: its output was held open by a child process", command,
                exitCode);
            return new ExecResult
            {
                Success  = exitCode == 0,
                ExitCode = exitCode,
                Error    = "exec.exe exited, but a child process kept its output open, the output was not collected.",
            };
        }

        string output = Truncate((await standardOutput).Trim());
        string error = Truncate((await standardError).Trim());

        if (exitCode == 0)
            Log.Information("Exec {Command} finished: {Output}", command, output);
        else
            Log.Warning("Exec {Command} exited with code {ExitCode}: {Error} {Output}", command, exitCode, error, output);

        return new ExecResult
        {
            Success        = exitCode == 0,
            ExitCode       = exitCode,
            StandardOutput = output,
            StandardError  = error,
        };
    }

    private static string Truncate(string output) => output.Length <= MaxReportedOutputLength
        ? output
        : output[..MaxReportedOutputLength] + $"\n... ({output.Length - MaxReportedOutputLength} more characters)";
}
