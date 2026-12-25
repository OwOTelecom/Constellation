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

namespace Constellation.Core.Weather.WeatherCompany;

/// <summary>
///     The Weather Company endpoints for almanac data.
/// </summary>
public static class AlmanacEndpoints
{
    /// <summary>
    ///     The time for which almanac responses are cached.
    /// </summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(12);

    /// <summary>
    ///     Creates the endpoint for 45 days of daily almanac data.
    /// </summary>
    /// <param name="start">The first day to request. Only the month and day are used.</param>
    /// <returns>The endpoint starting at <paramref name="start" />.</returns>
    public static ApiEndpoint<AlmanacResponse> Daily45Day(DateOnly start) => new("Almanac",
        "v3/wx/almanac/daily/45day?geocode={lat},{long}&format=json&units={units}" +
        start.ToString("'&startMonth='MM'&startDay='dd", CultureInfo.InvariantCulture), ApiFormat.Json, Lifetime);
}
