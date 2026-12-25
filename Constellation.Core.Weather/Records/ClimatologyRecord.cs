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

namespace Constellation.Core.Weather.Records;

/// <summary>
///     A record of daily temperature averages and records for a climatology station.
/// </summary>
[DataRecord("ClimatologyRecord", "Key")]
public sealed class ClimatologyRecord : I2Record
{
    /// <summary>
    ///     The climatology station identifier that keys the record.
    /// </summary>
    [XmlElement("Key")]
    public string? Key { get; set; }

    /// <summary>
    ///     The climatology for each day.
    /// </summary>
    [XmlElement("ClimoRec")]
    public ClimatologyDay[]? Days { get; set; }
}

/// <summary>
///     The temperature averages and records for one calendar day.
/// </summary>
public sealed class ClimatologyDay : ExtensibleElement
{
    /// <summary>
    ///     The climatology station identifier.
    /// </summary>
    [XmlAttribute("loc")]
    public string? Loc { get; set; }

    /// <summary>
    ///     The two digit month.
    /// </summary>
    [XmlAttribute("month")]
    public string? Month { get; set; }

    /// <summary>
    ///     The two digit day of the month.
    /// </summary>
    [XmlAttribute("day")]
    public string? Day { get; set; }

    /// <summary>
    ///     The average high temperature.
    /// </summary>
    [XmlAttribute("avgHigh")]
    public string? AvgHigh { get; set; }

    /// <summary>
    ///     The average low temperature.
    /// </summary>
    [XmlAttribute("avgLow")]
    public string? AvgLow { get; set; }

    /// <summary>
    ///     The record high temperature.
    /// </summary>
    [XmlAttribute("recHigh")]
    public string? RecHigh { get; set; }

    /// <summary>
    ///     The record low temperature.
    /// </summary>
    [XmlAttribute("recLow")]
    public string? RecLow { get; set; }

    /// <summary>
    ///     The year of the record high temperature.
    /// </summary>
    [XmlAttribute("recHighYear")]
    public string? RecHighYear { get; set; }

    /// <summary>
    ///     The year of the record low temperature.
    /// </summary>
    [XmlAttribute("recLowYear")]
    public string? RecLowYear { get; set; }
}
