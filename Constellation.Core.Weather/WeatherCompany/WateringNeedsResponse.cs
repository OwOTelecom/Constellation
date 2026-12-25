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
///     The response from <see cref="IndexEndpoints.WateringNeeds" />.
/// </summary>
[XmlRoot(RootElement)]
public sealed class WateringNeedsResponse : IndexResponse
{
    /// <summary>
    ///     The watering needs index forecast by 12 hour period.
    /// </summary>
    [XmlElement("wateringNeedsIndex12hour")]
    public WateringNeedsIndex? Index { get; set; }
}

/// <summary>
///     The watering needs index for each daypart.
/// </summary>
public sealed class WateringNeedsIndex : DaypartIndex
{
    /// <summary>
    ///     The index values.
    /// </summary>
    [XmlArray("wateringNeedsIndex")]
    [XmlArrayItem("wateringNeedsIndex")]
    public string?[]? Index { get; set; }

    /// <summary>
    ///     The category of each index value.
    /// </summary>
    [XmlArray("wateringNeedsCategory")]
    [XmlArrayItem("wateringNeedsCategory")]
    public string?[]? Category { get; set; }
}
