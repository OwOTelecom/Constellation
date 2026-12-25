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
using Constellation.Core.Database.Entities;
using Constellation.Core.Weather.Records;
using Constellation.Core.Weather.WeatherCompany;
using Constellation.Server.Moon.WeatherCompany;

namespace Constellation.Server.Moon.Sources;

/// <summary>
///     Collects daily almanac averages and records for each climate station.
/// </summary>
/// <param name="client">The client used to request almanac data.</param>
public sealed class ClimatologySource(WeatherCompanyClient client) : IRecordSource
{
    /// <inheritdoc />
    public TimeSpan Interval => AlmanacEndpoints.Lifetime;

    /// <inheritdoc />
    public Type RecordType => typeof(ClimatologyRecord);

    /// <inheritdoc />
    public async Task<IReadOnlyList<I2Record>> CollectAsync(StarLocations interests, CancellationToken cancellationToken)
    {
        DateOnly start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-7);
        Location[] stations =
        [
            .. interests.Cities.Where(location => !string.IsNullOrWhiteSpace(location.CliStn))
                .DistinctBy(location => location.CliStn),
        ];
        return
        [
            .. (await client.GetAllAsync(AlmanacEndpoints.Daily45Day(start), stations, cancellationToken))
            .Select(result => CreateRecord(result.Location.CliStn!, result.Response))
            .OfType<ClimatologyRecord>(),
        ];
    }

    private static ClimatologyDay? CreateDay(string station, string? date, int index, AlmanacResponse response)
    {
        string digits = string.Concat((date ?? "").Where(char.IsAsciiDigit));
        if (digits.Length != 4) return null;

        return new ClimatologyDay
        {
            Loc         = station,
            Month       = digits[..2],
            Day         = digits[2..],
            AvgHigh     = Format(response.TemperatureAverageMax, index),
            AvgLow      = Format(response.TemperatureAverageMin, index),
            RecHigh     = Format(response.TemperatureRecordMax, index),
            RecLow      = Format(response.TemperatureRecordMin, index),
            RecHighYear = Format(response.AlmanacRecordYearMax, index),
            RecLowYear  = Format(response.AlmanacRecordYearMin, index),
        };
    }

    private static ClimatologyRecord? CreateRecord(string station, AlmanacResponse response)
    {
        ClimatologyDay[] days =
        [
            .. (response.AlmanacRecordDate ?? []).Select((date, i) => CreateDay(station, date, i, response))
            .OfType<ClimatologyDay>(),
        ];
        return days.Length == 0
            ? null
            : new ClimatologyRecord
            {
                Key  = station,
                Days = days,
            };
    }

    private static string? Format(decimal?[]? values, int index) =>
        values?.ElementAtOrDefault(index)?.ToString(CultureInfo.InvariantCulture);
}
