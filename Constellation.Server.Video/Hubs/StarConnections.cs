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
using Constellation.Core.Database;
using Constellation.Core.Database.Entities;
using Microsoft.EntityFrameworkCore;

namespace Constellation.Server.Video.Hubs;

/// <summary>
///     Tracks which Star each receiver connection belongs to.
/// </summary>
/// <param name="factory">Creates the database contexts.</param>
public sealed class StarConnections(IDbContextFactory<DatabaseContext> factory)
{
    private static readonly ILogger Log = Serilog.Log.ForContext<StarConnections>();

    private readonly ConcurrentDictionary<string, Connection> connections = new();

    /// <summary>
    ///     Finds the Star of a connection.
    /// </summary>
    /// <param name="connectionId">The connection to look up.</param>
    /// <returns>The Star, or <see langword="null" /> when the connection is not tracked.</returns>
    public Star? Find(string connectionId) => this.connections.GetValueOrDefault(connectionId)?.Star;

    /// <summary>
    ///     Gets the key of an I2 Star from the database.
    /// </summary>
    /// <param name="starId">The ID of the Star.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The key, or <see langword="null" /> when there is no such Star.</returns>
    public async Task<string?> GetKeyAsync(Guid starId, CancellationToken cancellationToken)
    {
        await using DatabaseContext db = await factory.CreateDbContextAsync(cancellationToken);
        return await Receivers(db)
            .Where(star => star.Id == starId)
            .Select(star => star.Key)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    ///     Gets an I2 Star from the database.
    /// </summary>
    /// <param name="starId">The ID of the Star.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The Star, or <see langword="null" /> when there is none with this ID.</returns>
    public async Task<Star?> GetStarAsync(Guid starId, CancellationToken cancellationToken)
    {
        await using DatabaseContext db = await factory.CreateDbContextAsync(cancellationToken);
        return await Receivers(db).FirstOrDefaultAsync(star => star.Id == starId, cancellationToken);
    }

    /// <summary>
    ///     Stops tracking a connection.
    /// </summary>
    /// <param name="connectionId">The connection to remove.</param>
    public void Remove(string connectionId) => this.connections.TryRemove(connectionId, out _);

    /// <summary>
    ///     Refreshes the tracked Stars and drops connections whose key or feed changed.
    /// </summary>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>A task that completes when all connections were checked.</returns>
    public async Task RevalidateAsync(CancellationToken cancellationToken)
    {
        KeyValuePair<string, Connection>[] tracked = [.. this.connections];
        if (tracked.Length == 0) return;

        Guid[] ids = [.. tracked.Select(entry => entry.Value.Star.Id).Distinct()];
        await using DatabaseContext db = await factory.CreateDbContextAsync(cancellationToken);
        Dictionary<Guid, Star> current = await Receivers(db)
            .Where(star => ids.Contains(star.Id))
            .ToDictionaryAsync(star => star.Id, cancellationToken);

        foreach (KeyValuePair<string, Connection> entry in tracked)
        {
            Star star = entry.Value.Star;
            if (current.GetValueOrDefault(star.Id) is { } latest && latest.Key == star.Key && latest.FeedId == star.FeedId)
            {
                entry.Value.Star = latest;
                continue;
            }

            if (!this.connections.TryRemove(entry)) continue;

            Log.Warning("Dropping receiver {ConnectionId} of Star {StarId}: its key or feed changed", entry.Key, star.Id);
            entry.Value.Abort();
        }
    }

    /// <summary>
    ///     Starts tracking a connection.
    /// </summary>
    /// <param name="connectionId">The connection to track.</param>
    /// <param name="star">The Star that connected.</param>
    /// <param name="abort">Closes the connection.</param>
    public void Track
        (string connectionId, Star star, Action abort) => this.connections[connectionId] = new Connection(star, abort);

    private static IQueryable<Star> Receivers
        (DatabaseContext db) => db.Stars.AsNoTracking().Where(star => star.Model == StarModel.I2);

    private sealed class Connection(Star star, Action abort)
    {
        public Star Star { get; set; } = star;

        public Action Abort => abort;
    }
}
