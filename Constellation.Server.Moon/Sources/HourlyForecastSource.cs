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

using Constellation.Core.Database.Entities;
using Constellation.Core.Weather.Records;
using Constellation.Core.Weather.WeatherCompany;
using Constellation.Server.Moon.WeatherCompany;

namespace Constellation.Server.Moon.Sources;

/// <summary>
///     Collects hourly forecasts for the cities of a Star.
/// </summary>
/// <param name="client">The client used to request forecasts.</param>
public sealed class HourlyForecastSource(WeatherCompanyClient client)
    : LocationRecordSource<HourlyForecastResponse, HourlyForecast>(client, GeocodeEndpoints.HourlyForecast)
{
    /// <inheritdoc />
    protected override HourlyForecast? CreateRecord(Location location, HourlyForecastResponse response)
    {
        if (string.IsNullOrEmpty(location.CoopId) || response.Forecasts is not { Length: > 0 }) return null;

        return new HourlyForecast
        {
            Metadata  = response.Metadata,
            Forecasts = response.Forecasts,
            ClientKey = location.CoopId,
        };
    }
}
