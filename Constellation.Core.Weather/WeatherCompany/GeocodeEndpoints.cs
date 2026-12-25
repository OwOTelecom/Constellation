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
///     The Weather Company endpoints for conditions and forecasts at a coordinate.
/// </summary>
public static class GeocodeEndpoints
{
    /// <summary>
    ///     The endpoint for air quality reports.
    /// </summary>
    public static ApiEndpoint<AirQualityResponse> AirQuality { get; } = new(nameof(AirQuality),
        "v1/geocode/{lat}/{long}/airquality.xml?language={language}", ApiFormat.Xml, TimeSpan.FromHours(1));

    /// <summary>
    ///     The endpoint for current observations.
    /// </summary>
    public static ApiEndpoint<CurrentObservationsResponse> CurrentObservations { get; } = new(nameof(CurrentObservations),
        "v1/geocode/{lat}/{long}/observations/current.xml?language={language}&units={units}", ApiFormat.Xml,
        TimeSpan.FromMinutes(10));

    /// <summary>
    ///     The endpoint for the 7 day daily forecast.
    /// </summary>
    public static ApiEndpoint<DailyForecastResponse> DailyForecast { get; } = new(nameof(DailyForecast),
        "v1/geocode/{lat}/{long}/forecast/daily/7day.xml?language={language}&units={units}", ApiFormat.Xml,
        TimeSpan.FromMinutes(30));

    /// <summary>
    ///     The endpoint for the 48 hour hourly forecast.
    /// </summary>
    public static ApiEndpoint<HourlyForecastResponse> HourlyForecast { get; } = new(nameof(HourlyForecast),
        "v1/geocode/{lat}/{long}/forecast/hourly/48hour.xml?language={language}&units={units}", ApiFormat.Xml,
        TimeSpan.FromMinutes(30));
}
