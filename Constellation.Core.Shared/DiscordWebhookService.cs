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

using Microsoft.Extensions.Hosting;
using Serilog;

namespace Constellation.Core.Shared;

/// <summary>
///     Gives queued webhook commands up to five seconds to post during shutdown.
/// </summary>
public sealed class DiscordWebhookService : IHostedService
{
    private static readonly ILogger Log = Serilog.Log.ForContext<DiscordWebhookService>();

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <inheritdoc />
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        try
        {
            await DiscordWebhook.FlushAsync().WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);
        }
        catch (Exception exception) when (exception is TimeoutException or OperationCanceledException)
        {
            Log.Warning("Stopping before every command was posted to the Discord webhook");
        }
    }
}
