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

using JetBrains.Annotations;

namespace Constellation.Core.Weather.WeatherCompany;

/// <summary>
///     The response from <see cref="AlmanacEndpoints.Daily45Day" />.
/// </summary>
/// <remarks>The arrays are parallel, with one entry per day.</remarks>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class AlmanacResponse
{
    /// <summary>
    ///     The month and day of each entry.
    /// </summary>
    public string?[]? AlmanacRecordDate { get; set; }

    /// <summary>
    ///     The average high temperatures.
    /// </summary>
    public decimal?[]? TemperatureAverageMax { get; set; }

    /// <summary>
    ///     The average low temperatures.
    /// </summary>
    public decimal?[]? TemperatureAverageMin { get; set; }

    /// <summary>
    ///     The record high temperatures.
    /// </summary>
    public decimal?[]? TemperatureRecordMax { get; set; }

    /// <summary>
    ///     The record low temperatures.
    /// </summary>
    public decimal?[]? TemperatureRecordMin { get; set; }

    /// <summary>
    ///     The years of the record high temperatures.
    /// </summary>
    public decimal?[]? AlmanacRecordYearMax { get; set; }

    /// <summary>
    ///     The years of the record low temperatures.
    /// </summary>
    public decimal?[]? AlmanacRecordYearMin { get; set; }
}
