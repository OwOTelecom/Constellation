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
using System.Net.Http.Headers;
using Constellation.Core.Shared;
using Constellation.Core.Shared.Configuration;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Options;

namespace Constellation.Star.Receiver.Services;

/// <summary>
///     Runs commands, receives files and reports process status for SCMT.
/// </summary>
/// <param name="options">The receiver options.</param>
/// <param name="execRunner">Runs the received commands.</param>
public sealed class ScmtReceiverService
(
    IOptionsMonitor<ReceiverOptions> options,
    ExecRunner execRunner
) : HubReceiverService(options)
{
    private const int TransferBufferSize = 81920;

    private static readonly HttpClient Http = new()
    {
        Timeout = Timeout.InfiniteTimeSpan,
    };

    private static readonly TimeSpan TransferStallTimeout = TimeSpan.FromMinutes(1);

    /// <inheritdoc />
    protected override string Peer => "SCMT";

    /// <inheritdoc />
    protected override string? HubUrl(ReceiverOptions receiver) => receiver.Scmt.Enabled
        ? receiver.Scmt.HubUrl
        : null;

    /// <inheritdoc />
    protected override async Task RunAsync(HubConnection connection, ReceiverOptions receiver, CancellationToken token)
    {
        ScmtOptions current = receiver.Scmt;
        string[] processes = current.Processes.Length == 0
            ? ScmtOptions.DefaultProcesses
            : current.Processes;
        CueClock clock = new();

        connection.On<ExecRequest, ExecResult>(StarHubMethods.Exec,
            request => execRunner.RunAsync(request, receiver.Key, clock, token));
        connection.On<TransferRequest>(StarHubMethods.Download, request =>
        {
            _ = this.DownloadAsync(connection, receiver, request, token);
        });

        await connection.StartAsync(token);
        this.Log.Information("Connected to SCMT at {HubUrl} as Star {StarId}", current.HubUrl, receiver.StarId);

        using PeriodicTimer timer = new(current.StatusInterval);
        do
        {
            await connection.SendAsync(StarHubMethods.ReportStatus, new StarStatus
            {
                Processes = [.. processes.Select(ReadProcess)],
            }, token);
        }
        while (await timer.WaitForNextTickAsync(token));
    }

    private async Task DownloadAsync
        (HubConnection connection, ReceiverOptions receiver, TransferRequest request, CancellationToken cancellationToken)
    {
        TransferResult result;
        try
        {
            result = await this.ReceiveFileAsync(receiver, request, cancellationToken);
        }
        catch (Exception exception)
        {
            this.Log.Error(exception, "Transfer of {FileName} failed", request.FileName);
            result = new TransferResult
            {
                Id    = request.Id,
                Error = exception.Message,
            };
        }

        try
        {
            await connection.SendAsync(StarHubMethods.CompleteTransfer, result, cancellationToken);
        }
        catch (Exception exception)
        {
            this.Log.Error(exception, "Could not report the transfer of {FileName} to SCMT", request.FileName);
        }
    }

    private async Task<TransferResult> ReceiveFileAsync
        (ReceiverOptions receiver, TransferRequest request, CancellationToken cancellationToken)
    {
        ScmtOptions current = receiver.Scmt;
        if (!HubAuth.VerifyTransfer(receiver.Key, request, DateTimeOffset.UtcNow))
            throw new InvalidOperationException("Rejected: invalid or expired signature.");

        string path = Path.Combine(Path.GetFullPath(current.UploadDirectory), request.FileName);
        if (request.FileName.Length == 0 ||
            Path.GetFileName(request.FileName) != request.FileName ||
            request.FileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            Path.GetFullPath(path) != path)
            throw new InvalidOperationException($"Rejected: {request.FileName} is not a valid file name.");

        string partial = path + ".part";
        this.Log.Information("Receiving {FileName} ({Size} bytes) into {Path}", request.FileName, request.Size, path);

        using CancellationTokenSource stall = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        stall.CancelAfter(TransferStallTimeout);
        try
        {
            UriBuilder url = new(current.HubUrl);
            url.Path = $"{url.Path.TrimEnd('/')}{StarHubMethods.Transfers}/{request.Id:N}";
            using HttpRequestMessage message = new(HttpMethod.Get, url.Uri);
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token(receiver));
            using HttpResponseMessage response =
                await Http.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, stall.Token);
            response.EnsureSuccessStatusCode();
            if (response.Content.Headers.ContentLength is { } length && length != request.Size)
                throw new IOException($"SCMT offered {length} bytes instead of {request.Size}.");

            await using Stream content = await response.Content.ReadAsStreamAsync(stall.Token);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            FileStream file = new(partial, FileMode.Create, FileAccess.Write, FileShare.None, TransferBufferSize, true);
            try
            {
                await using (file)
                {
                    await CopyAsync(content, file, request.Size, stall);
                }

                File.Move(partial, path, true);
            }
            catch
            {
                TryDelete(partial);
                throw;
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException($"The transfer stalled for {TransferStallTimeout.TotalSeconds:0} seconds.");
        }

        this.Log.Information("Stored {Path} ({Bytes} bytes)", path, request.Size);
        return new TransferResult
        {
            Id      = request.Id,
            Success = true,
            Path    = path,
            Bytes   = request.Size,
        };
    }

    private static async Task CopyAsync(Stream content, FileStream file, long size, CancellationTokenSource stall)
    {
        byte[] buffer = new byte[TransferBufferSize];
        long bytes = 0;
        for (int read; (read = await content.ReadAsync(buffer, stall.Token)) > 0;)
        {
            if ((bytes += read) > size) throw new IOException($"Received more than the expected {size} bytes.");

            await file.WriteAsync(buffer.AsMemory(0, read), stall.Token);
            stall.CancelAfter(TransferStallTimeout);
        }

        if (bytes != size) throw new IOException($"Received {bytes} of {size} bytes.");

        file.Flush(true);
    }

    private static ProcessStatus ReadProcess(string name)
    {
        Process[] processes = Process.GetProcessesByName(name);
        try
        {
            return new ProcessStatus(name, processes.Length == 0
                ? null
                : DateTime.Now - processes.Min(process => process.StartTime));
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            return new ProcessStatus(name, TimeSpan.Zero);
        }
        finally
        {
            foreach (Process process in processes) process.Dispose();
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        { }
    }
}
