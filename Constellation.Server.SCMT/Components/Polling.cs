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

namespace Constellation.Server.SCMT.Components;

/// <summary>
///     Refreshes components periodically.
/// </summary>
public static class Polling
{
    /// <summary>
    ///     Runs a refresh every five seconds until cancelled, ignoring its failures.
    /// </summary>
    /// <param name="refresh">The refresh to run.</param>
    /// <param name="cancellationToken">Stops the polling.</param>
    /// <returns>A task that completes when polling stops.</returns>
    public static async Task RunAsync(Func<Task> refresh, CancellationToken cancellationToken)
    {
        using PeriodicTimer timer = new(TimeSpan.FromSeconds(5));
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
                try
                {
                    await refresh();
                }
                catch (Exception) when (!cancellationToken.IsCancellationRequested)
                { }
        }
        catch (OperationCanceledException)
        { }
        catch (ObjectDisposedException)
        { }
    }
}
