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

namespace Constellation.Core.Weather.WeatherCompany;

/// <summary>
///     The response from <see cref="IndexEndpoints.PollenForecast" />.
/// </summary>
[XmlRoot(RootElement)]
public sealed class PollenForecastResponse : IndexResponse
{
    /// <summary>
    ///     The pollen forecast by 12 hour period.
    /// </summary>
    [XmlElement("pollenForecast12hour")]
    public PollenForecastIndex? Index { get; set; }
}

/// <summary>
///     The pollen forecast for each daypart.
/// </summary>
public sealed class PollenForecastIndex : DaypartIndex
{
    /// <summary>
    ///     The grass pollen index values.
    /// </summary>
    [XmlArray("grassPollenIndex")]
    [XmlArrayItem("grassPollenIndex")]
    public string?[]? GrassPollenIndex { get; set; }

    /// <summary>
    ///     The category of each grass pollen index value.
    /// </summary>
    [XmlArray("grassPollenCategory")]
    [XmlArrayItem("grassPollenCategory")]
    public string?[]? GrassPollenCategory { get; set; }

    /// <summary>
    ///     The tree pollen index values.
    /// </summary>
    [XmlArray("treePollenIndex")]
    [XmlArrayItem("treePollenIndex")]
    public string?[]? TreePollenIndex { get; set; }

    /// <summary>
    ///     The category of each tree pollen index value.
    /// </summary>
    [XmlArray("treePollenCategory")]
    [XmlArrayItem("treePollenCategory")]
    public string?[]? TreePollenCategory { get; set; }

    /// <summary>
    ///     The ragweed pollen index values.
    /// </summary>
    [XmlArray("ragweedPollenIndex")]
    [XmlArrayItem("ragweedPollenIndex")]
    public string?[]? RagweedPollenIndex { get; set; }

    /// <summary>
    ///     The category of each ragweed pollen index value.
    /// </summary>
    [XmlArray("ragweedPollenCategory")]
    [XmlArrayItem("ragweedPollenCategory")]
    public string?[]? RagweedPollenCategory { get; set; }
}
