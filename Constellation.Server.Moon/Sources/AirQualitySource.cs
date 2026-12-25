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
using Constellation.Core.Weather.WeatherCompany;
using Constellation.Server.Moon.WeatherCompany;

namespace Constellation.Server.Moon.Sources;

/// <summary>
///     Collects air quality reports for cities with an EPA ID.
/// </summary>
/// <param name="client">The client used to request reports.</param>
public sealed class AirQualitySource(WeatherCompanyClient client) : IRecordSource
{
    private const string ReportDateFormat = "yyyy-MM-dd";

    /// <inheritdoc />
    public TimeSpan Interval => GeocodeEndpoints.AirQuality.Lifetime;

    /// <inheritdoc />
    public Type RecordType => typeof(AirQuality);

    /// <inheritdoc />
    public async Task<IReadOnlyList<I2Record>> CollectAsync(StarLocations interests, CancellationToken cancellationToken) =>
    [
        .. (await client.GetAllAsync(GeocodeEndpoints.AirQuality,
            [.. interests.Cities.Where(location => !string.IsNullOrEmpty(location.EpaId))], cancellationToken))
        .SelectMany(result => CreateRecords(result.Location.EpaId!, result.Response)),
    ];

    private static AirQualityMetadata CreateMetadata(string area, DateOnly date, GeocodeMetadata? metadata) => new()
    {
        Language      = metadata?.Language,
        TransactionId = metadata?.TransactionId,
        Version       = metadata?.Version,
        LocationId    = metadata?.LocationId,
        Latitude      = metadata?.Latitude,
        Longitude     = metadata?.Longitude,
        Units         = metadata?.Units,
        ExpireTime    = metadata?.ExpireTime,
        StatusCode    = metadata?.StatusCode,
        Unmapped      = metadata?.Unmapped,
        ClientKey     = area,
        Date          = date.ToString(AirQualityMetadata.DateFormat, CultureInfo.InvariantCulture),
    };

    private static IEnumerable<AirQuality> CreateRecords(string area, AirQualityResponse response)
    {
        foreach (AirQualityReport report in response.Reports ?? [])
        {
            if (GetDate(report) is not { } date) continue;

            yield return new AirQuality
            {
                Metadata = CreateMetadata(area, date, response.Metadata),
                Report   = report,
            };
        }
    }

    private static DateOnly? GetDate(AirQualityReport report) => report.ValidTimeLocal is { } time &&
                                                                 time.Length >= ReportDateFormat.Length &&
                                                                 DateOnly.TryParseExact(time.AsSpan(0, ReportDateFormat.Length),
                                                                     ReportDateFormat, CultureInfo.InvariantCulture,
                                                                     DateTimeStyles.None, out DateOnly date)
        ? date
        : null;
}
