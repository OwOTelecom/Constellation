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
using Constellation.Core.Shared.Configuration;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Options;
using Serilog;

namespace Constellation.Star.Receiver.Services;

/// <summary>
///     Keeps a hub connection open and reconnects after failures.
/// </summary>
/// <param name="options">The receiver options, read again for each connection.</param>
public abstract class HubReceiverService(IOptionsMonitor<ReceiverOptions> options) : BackgroundService
{
    private static readonly TimeSpan MinReconnectDelay = TimeSpan.FromSeconds(1);

    /// <summary>
    ///     The logger for the derived service type.
    /// </summary>
    protected ILogger Log => field ??= Serilog.Log.ForContext(this.GetType());

    /// <summary>
    ///     The server name used in log and error messages.
    /// </summary>
    protected abstract string Peer { get; }

    /// <summary>
    ///     Customizes the connection before it is built. The default does nothing.
    /// </summary>
    /// <param name="builder">The connection builder.</param>
    protected virtual void Configure(IHubConnectionBuilder builder)
    { }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        TimeSpan delay = MinReconnectDelay;
        while (!stoppingToken.IsCancellationRequested)
        {
            string? hubUrl = null;
            try
            {
                ReceiverOptions receiver = options.CurrentValue;
                delay  = TimeSpan.FromTicks(Math.Max(receiver.ReconnectDelay.Ticks, MinReconnectDelay.Ticks));
                hubUrl = this.HubUrl(receiver);
                if (hubUrl is not null) await this.ConnectAsync(receiver, hubUrl, stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException ||
                                              !stoppingToken.IsCancellationRequested)
            {
                this.LogFailed(exception, hubUrl, delay);
            }

            await Task.Delay(delay, stoppingToken);
        }
    }

    /// <summary>
    ///     Gets the hub URL to connect to.
    /// </summary>
    /// <param name="receiver">The current receiver options.</param>
    /// <returns>The URL, or <see langword="null" /> when the connection is disabled.</returns>
    protected abstract string? HubUrl(ReceiverOptions receiver);

    /// <summary>
    ///     Registers handlers, starts the connection and serves it until it ends.
    /// </summary>
    /// <param name="connection">The connection, which has not been started.</param>
    /// <param name="receiver">The options used for this connection.</param>
    /// <param name="token">Cancelled when the connection closes or the service stops.</param>
    /// <returns>A task that completes when the connection is no longer needed.</returns>
    protected abstract Task RunAsync(HubConnection connection, ReceiverOptions receiver, CancellationToken token);

    private async Task ConnectAsync(ReceiverOptions receiver, string hubUrl, CancellationToken stoppingToken)
    {
        using CancellationTokenSource closed = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);

        IHubConnectionBuilder builder = new HubConnectionBuilder()
            .WithUrl(hubUrl, http => http.AccessTokenProvider = () => Task.FromResult<string?>(Token(receiver)))
            .ConfigureLogging(logging => logging.AddSerilog());
        this.Configure(builder);
        await using HubConnection connection = builder.Build();

        Exception? closeReason = null;
        connection.Closed += exception =>
        {
            closeReason = exception;
            // ReSharper disable once AccessToDisposedClosure
            Cancel(closed);
            return Task.CompletedTask;
        };

        try
        {
            await this.RunAsync(connection, receiver, closed.Token);
        }
        catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
        {
            throw new IOException($"The connection to {this.Peer} was closed.", closeReason);
        }
        finally
        {
            await closed.CancelAsync();
        }
    }

    private void LogFailed(Exception exception, string? hubUrl, TimeSpan delay)
    {
        if (hubUrl is null) this.Log.Error(exception, "Could not read the receiver configuration, retrying in {Delay}", delay);
        else this.Log.Error(exception, "Connection to {Peer} at {HubUrl} failed, retrying in {Delay}", this.Peer, hubUrl, delay);
    }

    /// <summary>
    ///     Creates a new bearer token for this Star.
    /// </summary>
    /// <param name="receiver">The options that hold the Star identifier and key.</param>
    /// <returns>The signed token.</returns>
    protected static string Token(ReceiverOptions receiver) =>
        HubAuth.CreateStarToken(receiver.StarId, receiver.Key, DateTimeOffset.UtcNow);

    private static void Cancel(CancellationTokenSource source)
    {
        try
        {
            source.Cancel();
        }
        catch (ObjectDisposedException)
        { }
    }
}
