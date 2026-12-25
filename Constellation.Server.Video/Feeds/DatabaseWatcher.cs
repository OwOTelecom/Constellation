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

using Constellation.Core.Database;
using Constellation.Server.Video.Hubs;
using Npgsql;

namespace Constellation.Server.Video.Feeds;

/// <summary>
///     Keeps the running feeds in sync with the database.
/// </summary>
/// <param name="connections">The receivers to revalidate.</param>
/// <param name="feeds">The feeds to reconcile.</param>
/// <param name="configuration">Provides the database connection string.</param>
/// <remarks>
///     A pass runs on every change notification and at least every five seconds. All feeds are stopped on shutdown.
/// </remarks>
public sealed class DatabaseWatcher
(
    StarConnections connections,
    FeedManager feeds,
    IConfiguration configuration
) : BackgroundService
{
    private static readonly ILogger Log = Serilog.Log.ForContext<DatabaseWatcher>();
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    /// <inheritdoc />
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        await this.FlushAsync(cancellationToken);
        await feeds.StopAllAsync();
        await this.FlushAsync(cancellationToken);
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using NpgsqlConnection connection = new(configuration.GetConnectionString("Default"));
                await connection.OpenAsync(stoppingToken);
                await using (NpgsqlCommand listen = new($"LISTEN {DatabaseContext.ChangeChannel}", connection))
                {
                    await listen.ExecuteNonQueryAsync(stoppingToken);
                }

                while (true)
                {
                    await feeds.ReconcileAsync(stoppingToken);
                    await feeds.RunRequestsAsync(stoppingToken);
                    await connections.RevalidateAsync(stoppingToken);
                    await feeds.WriteStatusAsync(stoppingToken);
                    await connection.WaitAsync(TimeSpan.FromSeconds(5), stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                Log.Error(exception, "Watching the database for feed changes failed, retrying in {Delay}", RetryDelay);
            }

            await Task.Delay(RetryDelay, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    private async Task FlushAsync(CancellationToken cancellationToken)
    {
        try
        {
            await feeds.WriteStatusAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            Log.Warning(exception, "Could not write the feed status while stopping");
        }
    }
}
