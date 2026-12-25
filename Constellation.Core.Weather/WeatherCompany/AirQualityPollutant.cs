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
using Constellation.Core.Weather.Records;

namespace Constellation.Core.Weather.WeatherCompany;

/// <summary>
///     The air quality reported for one pollutant.
/// </summary>
public sealed class AirQualityPollutant : ExtensibleElement
{
    /// <summary>
    ///     The indicator of whether this is the primary pollutant.
    /// </summary>
    [XmlElement("primary_pollutant_ind")]
    public string? PrimaryIndicator { get; set; }

    /// <summary>
    ///     The pollutant name.
    /// </summary>
    [XmlElement("pollutant")]
    public string? Name { get; set; }

    /// <summary>
    ///     The phrase describing the pollutant.
    /// </summary>
    [XmlElement("pollutant_phrase")]
    public string? Phrase { get; set; }

    /// <summary>
    ///     The air quality index.
    /// </summary>
    [XmlElement("air_quality_idx")]
    public string? Index { get; set; }

    /// <summary>
    ///     The air quality category.
    /// </summary>
    [XmlElement("air_quality_cat")]
    public string? Category { get; set; }

    /// <summary>
    ///     The index of the air quality category.
    /// </summary>
    [XmlElement("air_quality_cat_idx")]
    public string? CategoryIndex { get; set; }
}
