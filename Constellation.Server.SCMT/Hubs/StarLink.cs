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

using System.Collections.Concurrent;
using System.IO.Pipelines;
using Constellation.Core.Database.Entities;
using Constellation.Core.Shared;
using Microsoft.AspNetCore.SignalR;

namespace Constellation.Server.SCMT.Hubs;

/// <summary>
///     Tracks connected Stars and sends them commands and files.
/// </summary>
/// <param name="hub">The hub context used to reach receivers.</param>
public sealed class StarLink(IHubContext<StarHub> hub)
{
    private static readonly TimeSpan ExecTimeout = TimeSpan.FromMinutes(1);
    private static readonly ILogger Log = Serilog.Log.ForContext<StarLink>();

    private readonly ConcurrentDictionary<Guid, LiveStar> stars = new();
    private readonly ConcurrentDictionary<Guid, Transfer> transfers = new();

    /// <summary>
    ///     Raised when a Star connects, disconnects or reports its status.
    /// </summary>
    public event Action? Changed;

    /// <summary>
    ///     Raised with the Star ID when a Star connects.
    /// </summary>
    public event Action<Guid>? Connected;

    /// <summary>
    ///     Raised with the Star ID and last update time when a Star disconnects.
    /// </summary>
    public event Action<Guid, DateTimeOffset>? Disconnected;

    /// <summary>
    ///     Claims a pending transfer so that its content can be sent.
    /// </summary>
    /// <param name="transferId">The transfer ID.</param>
    /// <param name="starId">The Star requesting the transfer.</param>
    /// <returns>
    ///     The transfer, or <see langword="null" /> when it is unknown, already claimed or for another Star.
    /// </returns>
    public Transfer? BeginTransfer(Guid transferId, Guid starId) =>
        this.transfers.TryGetValue(transferId, out Transfer? transfer) &&
        transfer.StarId == starId &&
        transfer.Started.TrySetResult()
            ? transfer
            : null;

    /// <summary>
    ///     Completes a transfer with the receiver's result.
    /// </summary>
    /// <param name="starId">The Star reporting the result.</param>
    /// <param name="result">The transfer result.</param>
    /// <remarks>Results for unknown transfers or other Stars are ignored.</remarks>
    public void CompleteTransfer(Guid starId, TransferResult result)
    {
        if (this.transfers.TryGetValue(result.Id, out Transfer? transfer) && transfer.StarId == starId)
            transfer.Result.TrySetResult(result);
    }

    /// <summary>
    ///     Records a Star's connection and aborts any previous one.
    /// </summary>
    /// <param name="id">The Star ID.</param>
    /// <param name="connectionId">The hub connection ID.</param>
    /// <param name="abort">Closes the connection.</param>
    public void Connect(Guid id, string connectionId, Action abort)
    {
        LiveStar live = new(connectionId, abort, [], DateTimeOffset.UtcNow);
        this.stars.AddOrUpdate(id, live, (_, old) =>
        {
            old.Abort();
            return live;
        });
        Log.Information("Star {StarId} connected as receiver {ConnectionId}", id, connectionId);
        this.Changed?.Invoke();
        this.Connected?.Invoke(id);
    }

    /// <summary>
    ///     Removes a Star's connection and cancels its transfers.
    /// </summary>
    /// <param name="id">The Star ID.</param>
    /// <param name="connectionId">The hub connection ID, ignored when it is no longer current.</param>
    public void Disconnect(Guid id, string connectionId)
    {
        if (!this.stars.TryGetValue(id, out LiveStar? live) ||
            live.ConnectionId != connectionId ||
            !this.stars.TryRemove(KeyValuePair.Create(id, live))) return;

        foreach (Transfer transfer in this.transfers.Values.Where(t => t.StarId == id)) transfer.Cancel();
        Log.Information("Star {StarId} disconnected (receiver {ConnectionId})", id, connectionId);
        this.Disconnected?.Invoke(id, live.LastUpdate);
        this.Changed?.Invoke();
    }

    /// <summary>
    ///     Closes a Star's connection, if it has one.
    /// </summary>
    /// <param name="id">The Star ID.</param>
    public void Drop(Guid id) => this.Get(id)?.Abort();

    /// <summary>
    ///     Sends a signed command to a Star and waits up to one minute for the result.
    /// </summary>
    /// <param name="id">The Star ID.</param>
    /// <param name="key">The Star key that signs the command.</param>
    /// <param name="command">The command to run.</param>
    /// <param name="async">Whether to send the command in asynchronous mode.</param>
    /// <returns>The result, which reports a failure when the Star cannot be reached.</returns>
    public async Task<ExecResult> ExecAsync(Guid id, string key, string command, bool async)
    {
        if (this.Get(id) is not { } live) return ExecResult.Failed("The Star's receiver is not connected.");

        using CancellationTokenSource timeout = new(ExecTimeout);
        Log.Information("Sending exec to Star {StarId}{Mode}: {Command}", id, async
            ? " (async)"
            : "", command);
        try
        {
            ExecResult? result = await hub.Clients.Client(live.ConnectionId)
                .InvokeAsync<ExecResult?>(StarHubMethods.Exec,
                    HubAuth.SignExec(key, command, DateTimeOffset.UtcNow, async: async), timeout.Token);
            return result ?? ExecResult.Failed("The receiver returned no result.");
        }
        catch (OperationCanceledException)
        {
            return ExecResult.Failed($"The receiver did not report a result within {ExecTimeout.TotalSeconds:0} seconds.");
        }
        catch (Exception exception)
        {
            Log.Error(exception, "Could not send exec to Star {StarId}: {Command}", id, command);
            return ExecResult.Failed(exception.Message);
        }
    }

    /// <summary>
    ///     Gets the live state of a Star.
    /// </summary>
    /// <param name="id">The Star ID.</param>
    /// <returns>The state, or <see langword="null" /> when the Star is not connected.</returns>
    public LiveStar? Get(Guid id) => this.stars.GetValueOrDefault(id);

    /// <summary>
    ///     Updates the live state of a Star from a status report.
    /// </summary>
    /// <param name="id">The Star ID.</param>
    /// <param name="connectionId">The hub connection ID. Reports from an outdated connection are ignored.</param>
    /// <param name="status">The reported status.</param>
    public void Report(Guid id, string connectionId, StarStatus status)
    {
        if (this.Get(id) is not { } live || live.ConnectionId != connectionId) return;

        if (this.stars.TryUpdate(id, live with
            {
                Processes = [.. status.Processes.Select(p => new StarProcess(p.Name, p.Uptime))],
                LastUpdate = DateTimeOffset.UtcNow,
            }, live)) this.Changed?.Invoke();
    }

    /// <summary>
    ///     Sends a file to a Star and waits for the receiver's result.
    /// </summary>
    /// <param name="id">The Star ID.</param>
    /// <param name="key">The Star key that signs the transfer.</param>
    /// <param name="fileName">The file name on the Star.</param>
    /// <param name="size">The exact content size, in bytes.</param>
    /// <param name="content">The content to send.</param>
    /// <param name="progress">Receives the total bytes sent so far.</param>
    /// <param name="cancellationToken">Cancels the transfer.</param>
    /// <returns>The result, which reports a failure when the receiver is disconnected or too slow.</returns>
    public async Task<TransferResult> SendFileAsync
    (
        Guid id,
        string key,
        string fileName,
        long size,
        Stream content,
        IProgress<long>? progress = null,
        CancellationToken cancellationToken = default
    )
    {
        if (this.Get(id) is not { } live) return Failed("The Star's receiver is not connected.");

        using CancellationTokenSource abort = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Transfer transfer = new(id, size, new Pipe(), abort);
        Guid transferId = Guid.NewGuid();
        this.transfers[transferId] = transfer;
        Log.Information("Sending {FileName} ({Size} bytes) to Star {StarId}", fileName, size, id);
        Exception? failure = new IOException("The transfer was abandoned.");
        try
        {
            await hub.Clients.Client(live.ConnectionId)
                .SendAsync(StarHubMethods.Download,
                    HubAuth.SignTransfer(key, transferId, fileName, size, DateTimeOffset.UtcNow), abort.Token);
            if (await Task.WhenAny(transfer.Started.Task, transfer.Result.Task)
                    .WaitAsync(TimeSpan.FromSeconds(30), abort.Token) ==
                transfer.Result.Task) return await transfer.Result.Task;

            byte[] buffer = new byte[81920];
            long total = 0;
            await using (Stream writer = transfer.Pipe.Writer.AsStream(true))
            {
                for (int read; (read = await content.ReadAsync(buffer, abort.Token)) > 0;)
                {
                    await writer.WriteAsync(buffer.AsMemory(0, read), abort.Token);
                    total += read;
                    progress?.Report(total);
                }
            }

            if (total != size) return Failed($"The file ended after {total} of {size} bytes.");

            failure = null;
            await transfer.Pipe.Writer.CompleteAsync();
            return await transfer.Result.Task.WaitAsync(TimeSpan.FromMinutes(2), abort.Token);
        }
        catch (TimeoutException)
        {
            return Failed("The receiver did not respond in time.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Failed("The Star's receiver disconnected during the transfer.");
        }
        finally
        {
            this.transfers.TryRemove(KeyValuePair.Create(transferId, transfer));
            await transfer.Pipe.Writer.CompleteAsync(failure);
        }

        TransferResult Failed(string error) => new()
        {
            Error = error,
        };
    }
}

/// <summary>
///     The live state of a connected Star.
/// </summary>
/// <param name="ConnectionId">The hub connection ID.</param>
/// <param name="Abort">Closes the connection.</param>
/// <param name="Processes">The processes last reported by the receiver.</param>
/// <param name="LastUpdate">When the Star connected or last reported its status.</param>
public sealed record LiveStar(string ConnectionId, Action Abort, IReadOnlyList<StarProcess> Processes, DateTimeOffset LastUpdate);

/// <summary>
///     A file transfer to a Star.
/// </summary>
/// <param name="StarId">The receiving Star's ID.</param>
/// <param name="Size">The content size, in bytes.</param>
/// <param name="Pipe">The pipe that carries the content to the download request.</param>
/// <param name="Abort">Cancels the transfer.</param>
public sealed record Transfer(Guid StarId, long Size, Pipe Pipe, CancellationTokenSource Abort)
{
    /// <summary>
    ///     Completes when the receiver starts the download.
    /// </summary>
    public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    ///     Completes with the receiver's result.
    /// </summary>
    public TaskCompletionSource<TransferResult> Result { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    ///     Cancels the transfer, if it is still running.
    /// </summary>
    public void Cancel()
    {
        try
        {
            this.Abort.Cancel();
        }
        catch (ObjectDisposedException)
        { }
    }
}
