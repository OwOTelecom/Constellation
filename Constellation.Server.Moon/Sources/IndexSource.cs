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
///     Collects a daypart index for the cities of a Star.
/// </summary>
/// <param name="client">The client used to request the index.</param>
/// <param name="endpoint">The endpoint that provides the index.</param>
/// <param name="copyIndex">
///     Copies the index to the record and returns it, or <see langword="null" /> when the response has none.
/// </param>
/// <param name="clientKey">Selects the record key of a location. Locations without one are skipped.</param>
/// <typeparam name="TResponse">The API response type.</typeparam>
/// <typeparam name="TRecord">The record type.</typeparam>
public sealed class IndexSource<TResponse, TRecord>
(
    WeatherCompanyClient client,
    ApiEndpoint<TResponse> endpoint,
    Func<TRecord, TResponse, DaypartIndex?> copyIndex,
    Func<Location, string?> clientKey
) : LocationRecordSource<TResponse, TRecord>(client, endpoint)
    where TResponse : IndexResponse where TRecord : IndexRecord, new()
{
    /// <inheritdoc />
    protected override TRecord? CreateRecord(Location location, TResponse response)
    {
        TRecord record = new()
        {
            ClientKey = clientKey(location),
            Metadata  = response.Metadata,
            Unmapped  = response.Unmapped,
        };
        return string.IsNullOrEmpty(record.ClientKey) || copyIndex(record, response) is null
            ? null
            : record;
    }
}
