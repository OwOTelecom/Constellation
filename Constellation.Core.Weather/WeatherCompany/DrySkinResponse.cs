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
///     The response from <see cref="IndexEndpoints.DrySkin" />.
/// </summary>
[XmlRoot(RootElement)]
public sealed class DrySkinResponse : IndexResponse
{
    /// <summary>
    ///     The dry skin index forecast by 12 hour period.
    /// </summary>
    [XmlElement("drySkinIndex12hour")]
    public DrySkinIndex? Index { get; set; }
}

/// <summary>
///     The dry skin index for each daypart.
/// </summary>
public sealed class DrySkinIndex : DaypartIndex
{
    /// <summary>
    ///     The index values.
    /// </summary>
    [XmlArray("drySkinIndex")]
    [XmlArrayItem("drySkinIndex")]
    public string?[]? Index { get; set; }

    /// <summary>
    ///     The category of each index value.
    /// </summary>
    [XmlArray("drySkinCategory")]
    [XmlArrayItem("drySkinCategory")]
    public string?[]? Category { get; set; }
}
