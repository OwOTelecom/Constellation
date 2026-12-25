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

using System.Xml.Serialization;
using Constellation.Core.Weather.WeatherCompany;

namespace Constellation.Core.Weather.Records;

/// <summary>
///     Response metadata extended with the key fields of an <see cref="AirQuality" /> record.
/// </summary>
public sealed class AirQualityMetadata : GeocodeMetadata
{
    /// <summary>
    ///     The format of <see cref="Date" />.
    /// </summary>
    public const string DateFormat = "yyyyMMdd";

    /// <summary>
    ///     The air quality area identifier that keys the record.
    /// </summary>
    [XmlElement("ClientKey")]
    public string? ClientKey { get; set; }

    /// <summary>
    ///     The local date of the report, in <see cref="DateFormat" />.
    /// </summary>
    [XmlElement("Date")]
    public string? Date { get; set; }
}
