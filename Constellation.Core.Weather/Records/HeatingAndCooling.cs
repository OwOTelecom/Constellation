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
///     A heating and cooling index forecast record for a location.
/// </summary>
[DataRecord("HeatingAndCooling", "clientKey", ExpirationXPath = "metadata/expireTimeGmt", ExpirationTime = 28800,
    ExpirationType = RecordTimeFormat.Epoch)]
public sealed class HeatingAndCooling : IndexRecord
{
    /// <summary>
    ///     The heating and cooling index forecast by 12 hour period.
    /// </summary>
    [XmlElement("heatingCoolingIndex12hour")]
    public HeatingAndCoolingIndex? Index { get; set; }
}
