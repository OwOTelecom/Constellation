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
///     The response from <see cref="IndexEndpoints.MosquitoActivity" />.
/// </summary>
[XmlRoot(RootElement)]
public sealed class MosquitoActivityResponse : IndexResponse
{
    /// <summary>
    ///     The mosquito activity index forecast by 12 hour period.
    /// </summary>
    [XmlElement("mosquitoIndex12hour")]
    public MosquitoActivityIndex? Index { get; set; }
}

/// <summary>
///     The mosquito activity index for each daypart.
/// </summary>
public sealed class MosquitoActivityIndex : DaypartIndex
{
    /// <summary>
    ///     The index values.
    /// </summary>
    [XmlArray("mosquitoIndex")]
    [XmlArrayItem("mosquitoIndex")]
    public string?[]? Index { get; set; }

    /// <summary>
    ///     The category of each index value.
    /// </summary>
    [XmlArray("mosquitoCategory")]
    [XmlArrayItem("mosquitoCategory")]
    public string?[]? Category { get; set; }
}
