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
///     The base type for index forecasts split by daypart.
/// </summary>
/// <remarks>The arrays are parallel, with one entry per forecast period.</remarks>
public abstract class DaypartIndex : ExtensibleElement
{
    /// <summary>
    ///     The times at which each forecast period becomes valid.
    /// </summary>
    [XmlArray("fcstValid")]
    [XmlArrayItem("fcstValid")]
    public string?[]? FcstValid { get; set; }

    /// <summary>
    ///     The local times at which each forecast period becomes valid.
    /// </summary>
    [XmlArray("fcstValidLocal")]
    [XmlArrayItem("fcstValidLocal")]
    public string?[]? FcstValidLocal { get; set; }

    /// <summary>
    ///     The day or night indicators.
    /// </summary>
    [XmlArray("dayInd")]
    [XmlArrayItem("dayInd")]
    public string?[]? DayInd { get; set; }

    /// <summary>
    ///     The forecast numbers, serialized as <c>num</c>.
    /// </summary>
    [XmlArray("num")]
    [XmlArrayItem("num")]
    public string?[]? Num { get; set; }

    /// <summary>
    ///     The daypart names.
    /// </summary>
    [XmlArray("daypartName")]
    [XmlArrayItem("daypartName")]
    public string?[]? DaypartName { get; set; }
}
