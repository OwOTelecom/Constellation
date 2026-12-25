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
///     A record source that requests one endpoint for each city.
/// </summary>
/// <param name="client">The client used to request data.</param>
/// <param name="endpoint">The endpoint to request. Its lifetime sets the delivery interval.</param>
/// <typeparam name="TResponse">The API response type.</typeparam>
/// <typeparam name="TRecord">The record type.</typeparam>
public abstract class LocationRecordSource<TResponse, TRecord>
    (WeatherCompanyClient client, ApiEndpoint<TResponse> endpoint) : IRecordSource
    where TResponse : class where TRecord : I2Record
{
    /// <inheritdoc />
    public TimeSpan Interval => endpoint.Lifetime;

    /// <inheritdoc />
    public Type RecordType => typeof(TRecord);

    /// <summary>
    ///     Whether national locations are requested too. Defaults to <see langword="false" />.
    /// </summary>
    protected virtual bool IncludeNational => false;

    /// <inheritdoc />
    public async Task<IReadOnlyList<I2Record>> CollectAsync(StarLocations interests, CancellationToken cancellationToken) =>
    [
        .. (await client.GetAllAsync(endpoint, this.IncludeNational
            ? [.. interests.Cities.UnionBy(interests.National, location => location.Key)]
            : interests.Cities, cancellationToken))
        .Select(result => this.CreateRecord(result.Location, result.Response))
        .OfType<TRecord>(),
    ];

    /// <summary>
    ///     Creates the record of a location from its response.
    /// </summary>
    /// <param name="location">The location that was requested.</param>
    /// <param name="response">The response for the location.</param>
    /// <returns>The record, or <see langword="null" /> to skip the location.</returns>
    protected abstract TRecord? CreateRecord(Location location, TResponse response);
}
