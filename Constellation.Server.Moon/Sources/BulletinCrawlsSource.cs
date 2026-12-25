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

using Constellation.Core.Weather.Records;
using Constellation.Server.Moon.Alerts;

namespace Constellation.Server.Moon.Sources;

/// <summary>
///     Collects the active local alerts as one record of bulletin crawls.
/// </summary>
/// <param name="feed">The feed that provides the alerts.</param>
public sealed class BulletinCrawlsSource(AlertFeed feed) : IRecordSource
{
    private static readonly ILogger Log = Serilog.Log.ForContext<BulletinCrawlsSource>();

    /// <inheritdoc />
    public TimeSpan Interval => AlertFeed.Interval;

    /// <inheritdoc />
    public bool Priority => true;

    /// <inheritdoc />
    public Type RecordType => typeof(BulletinCrawls);

    /// <inheritdoc />
    public async Task<IReadOnlyList<I2Record>> CollectAsync(StarLocations interests, CancellationToken cancellationToken)
    {
        if (await feed.GetActiveAsync(interests.Local, cancellationToken) is not { } alerts) return [];

        List<Bulletin> bulletins = [];
        DateTimeOffset? expiration = null;
        foreach (ActiveAlert active in alerts.OrderByDescending(active => active.Style.Priority)
                     .ThenByDescending(active => active.Expiration))
        {
            if (await feed.GetTextAsync(active.Alert, cancellationToken) is not { } text)
            {
                Log.Warning("Skipping bulletin for alert {DetailKey} because it has no text", active.Alert.DetailKey);
                continue;
            }

            bulletins.Add(CreateBulletin(bulletins.Count, active, text));
            if (expiration is null || active.Expiration < expiration) expiration = active.Expiration;
        }

        return
        [
            new BulletinCrawls
            {
                Expiration = AlertFormat.Time(expiration ?? DateTimeOffset.UtcNow + this.Interval),
                Bulletins  = [.. bulletins],
            },
        ];
    }

    private static Bulletin CreateBulletin(int index, ActiveAlert active, string text) => new()
    {
        Index        = index,
        Label        = AlertFormat.SingleLine(active.Alert.EventDescription),
        Text         = text,
        VisualStyle  = active.Style.VisualStyle,
        AudioStyle   = active.Style.AudioStyle,
        Priority     = active.Style.Priority,
        Phenomena    = active.Phenomena,
        Significance = active.Significance,
    };
}
