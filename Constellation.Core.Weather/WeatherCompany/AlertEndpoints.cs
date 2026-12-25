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

namespace Constellation.Core.Weather.WeatherCompany;

/// <summary>
///     The Weather Company endpoints for weather alerts.
/// </summary>
public static class AlertEndpoints
{
    private const string HeadlinesPath = "v3/alerts/headlines?geocode={lat},{long}&format=json&language={language}";
    private static readonly TimeSpan HeadlinesLifetime = TimeSpan.FromSeconds(90);
    /// <summary>
    ///     The endpoint for the first page of alert headlines at a location.
    /// </summary>
    public static readonly ApiEndpoint<AlertHeadlinesResponse> Headlines =
        new("AlertHeadlines", HeadlinesPath, ApiFormat.Json, HeadlinesLifetime);
    /// <summary>
    ///     The endpoint for a later page of alert headlines.
    /// </summary>
    /// <remarks>The <c>next</c> token comes from <see cref="AlertHeadlinesMetadata.Next" />.</remarks>
    public static readonly ApiEndpoint<AlertHeadlinesResponse> HeadlinesPage =
        new("AlertHeadlinesPage", $"{HeadlinesPath}&next={{next}}", ApiFormat.Json, HeadlinesLifetime);
    /// <summary>
    ///     The endpoint for the full text of one alert.
    /// </summary>
    public static readonly ApiEndpoint<AlertDetailResponse> Detail =
        new("AlertDetail", "v3/alerts/detail?alertId={alertId}&format=json&language={language}", ApiFormat.Json,
            TimeSpan.FromHours(1));
}
