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
using System.Globalization;
using Constellation.Core.Database.Entities;
using Constellation.Core.Weather.WeatherCompany;
using Constellation.Server.Moon.WeatherCompany;

namespace Constellation.Server.Moon.Alerts;

/// <summary>
///     Collects the active alerts for a set of locations.
/// </summary>
/// <param name="client">The client used to request alerts.</param>
/// <remarks>The last known alerts of a location are reused when a request fails.</remarks>
public sealed class AlertFeed(WeatherCompanyClient client)
{
    /// <summary>
    ///     The refresh interval of the sources that use this feed.
    /// </summary>
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(2);

    private static readonly ILogger Log = Serilog.Log.ForContext<AlertFeed>();

    private readonly ConcurrentDictionary<(decimal? Lat, decimal? Long), IReadOnlyList<AlertHeadline>> lastKnown = new();

    /// <summary>
    ///     Gets the active alerts for the given locations.
    /// </summary>
    /// <param name="locations">The locations to check. Those without coordinates are ignored.</param>
    /// <param name="cancellationToken">Cancels the requests.</param>
    /// <returns>
    ///     The distinct active alerts, or <see langword="null" /> when none are known and a location could not be
    ///     checked.
    /// </returns>
    public async Task<IReadOnlyList<ActiveAlert>?> GetActiveAsync
        (IReadOnlyList<Location> locations, CancellationToken cancellationToken)
    {
        List<AlertHeadline> current = [];
        bool complete = true;
        foreach (Location location in locations.Where(location => location is { Lat: not null, Long: not null })
                     .DistinctBy(location => (location.Lat, location.Long)))
        {
            (decimal?, decimal?) point = (location.Lat, location.Long);
            if (await this.GetHeadlinesAsync(location, cancellationToken) is { } alerts) this.lastKnown[point] = alerts;

            if (this.lastKnown.TryGetValue(point, out IReadOnlyList<AlertHeadline>? known)) current.AddRange(known);
            else complete = false;
        }

        IReadOnlyList<ActiveAlert> active = SelectActive(current, DateTimeOffset.UtcNow);
        return complete || active.Count > 0
            ? active
            : null;
    }

    /// <summary>
    ///     Gets the full text of an alert as a single line.
    /// </summary>
    /// <param name="alert">The alert to describe.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    ///     The description and instruction, the headline when no detail is available, or <see langword="null" /> without
    ///     either.
    /// </returns>
    public async Task<string?> GetTextAsync(AlertHeadline alert, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(alert.DetailKey)) return GetHeadline(alert);

        Dictionary<string, string> tokens = new()
        {
            ["alertId"] = alert.DetailKey,
        };
        AlertDetailResponse? response = await client.GetAsync(AlertEndpoints.Detail, tokens, cancellationToken);
        return (response?.AlertDetail?.Texts ?? []).Select(Combine).FirstOrDefault(text => text is not null) ??
               GetHeadline(alert);
    }

    private async Task<IReadOnlyList<AlertHeadline>?> GetHeadlinesAsync(Location location, CancellationToken cancellationToken)
    {
        Dictionary<string, string> tokens = WeatherCompanyClient.Tokens(location);
        ApiResult<AlertHeadlinesResponse> page = await client.TryGetAsync(AlertEndpoints.Headlines, tokens, cancellationToken);
        List<AlertHeadline> alerts = [];
        for (int i = 1; page.Success; i++)
        {
            alerts.AddRange(page.Data?.Alerts ?? []);
            if (i >= 20 || page.Data?.Metadata?.Next is not { } next) return alerts;

            tokens["next"] = next.ToString(CultureInfo.InvariantCulture);
            page           = await client.TryGetAsync(AlertEndpoints.HeadlinesPage, tokens, cancellationToken);
        }

        return null;
    }

    /// <summary>
    ///     Gets the headline of an alert as a single line.
    /// </summary>
    /// <param name="alert">The alert to describe.</param>
    /// <returns>
    ///     The headline text, the event description when it is blank, or <see langword="null" /> when both are blank.
    /// </returns>
    public static string? GetHeadline(AlertHeadline alert) =>
        AlertFormat.SingleLine(alert.HeadlineText) ?? AlertFormat.SingleLine(alert.EventDescription);

    private static string? Combine(AlertText text)
    {
        string? description = AlertFormat.SingleLine(text.Description) ?? AlertFormat.SingleLine(text.Overview);
        string? instruction = AlertFormat.SingleLine(text.Instruction);
        if (description is null || instruction is null) return description ?? instruction;

        return description.Contains(instruction, StringComparison.Ordinal)
            ? description
            : $"{description} {instruction}";
    }

    private static ActiveAlert? CreateActive(AlertHeadline alert, DateTimeOffset now)
    {
        DateTimeOffset? expire = AlertFormat.FromUnix(alert.ExpireTimeUtc);
        DateTimeOffset? end = AlertFormat.FromUnix(alert.EndTimeUtc);
        if ((expire < end
                ? expire
                : end ?? expire) is not { } expiration)
        {
            Log.Warning("Skipping alert {DetailKey} because it has no expiration", alert.DetailKey);
            return null;
        }

        if (expiration <= now) return null;

        string phenomena = alert.Phenomena?.Trim() ?? "";
        (string significance, AlertStyle style) = AlertStyles.Find(phenomena, alert.Significance?.Trim() ?? "");
        return new ActiveAlert(alert, phenomena, significance, style, expiration);
    }

    private static string GetEventId(AlertHeadline alert) => string.IsNullOrEmpty(alert.EventTrackingNumber?.Trim('0', ' '))
        ? alert.Identifier ?? alert.DetailKey ?? ""
        : $"{alert.OfficeCode}.{alert.Phenomena}.{alert.Significance}.{alert.EventTrackingNumber}";

    private static bool IsCancelled(AlertHeadline alert) => alert.MessageTypeCode == 3 ||
                                                            string.Equals(alert.MessageType, "Cancel",
                                                                StringComparison.OrdinalIgnoreCase);

    private static IReadOnlyList<ActiveAlert> SelectActive(List<AlertHeadline> alerts, DateTimeOffset now)
    {
        HashSet<(string Event, string? Area)> cancelled =
            [.. alerts.Where(IsCancelled).Select(alert => (GetEventId(alert), alert.AreaId))];
        return
        [
            .. alerts.Where(alert => !IsCancelled(alert) && !cancelled.Contains((GetEventId(alert), alert.AreaId)))
                .OrderByDescending(alert => alert.ProcessTimeUtc)
                .Select(alert => CreateActive(alert, now))
                .OfType<ActiveAlert>()
                .DistinctBy(active => GetEventId(active.Alert)),
        ];
    }
}
