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

using System.Globalization;
using Constellation.Core.Weather.Records;
using Constellation.Server.Moon.Alerts;

namespace Constellation.Server.Moon.Sources;

/// <summary>
///     Collects the three most important local alert headlines.
/// </summary>
/// <param name="feed">The feed that provides the alerts.</param>
/// <remarks>Unused headline slots are filled with records that have no text.</remarks>
public sealed class HeadlineSource(AlertFeed feed) : IRecordSource
{
    private const int HeadlineCount = 3;

    private static readonly ILogger Log = Serilog.Log.ForContext<HeadlineSource>();

    /// <inheritdoc />
    public TimeSpan Interval => AlertFeed.Interval;

    /// <inheritdoc />
    public bool Priority => true;

    /// <inheritdoc />
    public Type RecordType => typeof(Headline);

    /// <inheritdoc />
    public async Task<IReadOnlyList<I2Record>> CollectAsync(StarLocations interests, CancellationToken cancellationToken)
    {
        if (await feed.GetActiveAsync(interests.Local, cancellationToken) is not { } alerts) return [];

        List<Headline> headlines = [];
        foreach (ActiveAlert active in alerts.OrderByDescending(GetPriority)
                     .ThenByDescending(active => active.Expiration))
        {
            if (AlertFeed.GetHeadline(active.Alert) is not { } text)
                Log.Warning("Skipping headline for alert {DetailKey} because it has no text", active.Alert.DetailKey);
            else if (headlines.All(headline => headline.Text != text))
                headlines.Add(CreateHeadline(headlines.Count, active, text));

            if (headlines.Count == HeadlineCount) break;
        }

        string expiration = AlertFormat.Time(DateTimeOffset.UtcNow + this.Interval);
        while (headlines.Count < HeadlineCount)
            headlines.Add(new Headline
            {
                Key        = FormatKey(headlines.Count),
                Expiration = expiration,
            });

        return headlines;
    }

    private static Headline CreateHeadline(int index, ActiveAlert active, string text)
    {
        string? vocalCode = AlertVocals.FindCode(active.Phenomena, active.Significance);
        return new Headline
        {
            Key          = FormatKey(index),
            ProcTm       = AlertFormat.Time(AlertFormat.FromUnix(active.Alert.ProcessTimeUtc) ?? DateTimeOffset.UtcNow),
            Text         = text,
            Expiration   = AlertFormat.Time(active.Expiration),
            VocalCd      = vocalCode,
            Priority     = GetPriority(active),
            Phenomena    = active.Phenomena,
            Significance = active.Significance,
            VocalSeq = vocalCode is null
                ? null
                : AlertVocals.CreateSequence(active.Phenomena, active.Significance),
        };
    }

    private static string FormatKey(int index) => index.ToString(CultureInfo.InvariantCulture);

    private static int GetPriority(ActiveAlert active) => active.Style.HeadlinePriority ?? active.Style.Priority;
}
