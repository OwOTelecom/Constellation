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
///     The response from <see cref="IndexEndpoints.HeatingAndCooling" />.
/// </summary>
[XmlRoot(RootElement)]
public sealed class HeatingAndCoolingResponse : IndexResponse
{
    /// <summary>
    ///     The heating and cooling index forecast by 12 hour period.
    /// </summary>
    [XmlElement("heatingCoolingIndex12hour")]
    public HeatingAndCoolingIndex? Index { get; set; }
}

/// <summary>
///     The heating and cooling index for each daypart.
/// </summary>
public sealed class HeatingAndCoolingIndex : DaypartIndex
{
    /// <summary>
    ///     The index values.
    /// </summary>
    [XmlArray("heatingCoolingIndex")]
    [XmlArrayItem("heatingCoolingIndex")]
    public string?[]? Index { get; set; }

    /// <summary>
    ///     The category of each index value.
    /// </summary>
    [XmlArray("heatingCoolingCategory")]
    [XmlArrayItem("heatingCoolingCategory")]
    public string?[]? Category { get; set; }
}
