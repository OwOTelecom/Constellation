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
///     Collects current observations for local and national cities.
/// </summary>
/// <param name="client">The client used to request observations.</param>
public sealed class CurrentObservationsSource(WeatherCompanyClient client)
    : LocationRecordSource<CurrentObservationsResponse, CurrentObservations>(client, GeocodeEndpoints.CurrentObservations)
{
    /// <inheritdoc />
    protected override bool IncludeNational => true;

    /// <inheritdoc />
    protected override CurrentObservations? CreateRecord(Location location, CurrentObservationsResponse response)
    {
        string? station = string.IsNullOrEmpty(location.PrimTecci)
            ? location.ObsStn
            : location.PrimTecci;
        if (string.IsNullOrEmpty(station) || response.Observation is null) return null;

        return new CurrentObservations
        {
            Metadata    = response.Metadata,
            Observation = response.Observation,
            ClientKey   = station,
        };
    }
}
