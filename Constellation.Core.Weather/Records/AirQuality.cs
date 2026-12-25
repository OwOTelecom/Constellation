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
///     An air quality record keyed by area, date and data type.
/// </summary>
[DataRecord("AirQuality", "metadata/ClientKey", "metadata/Date", "airqualityreport/data_type",
    ExpirationXPath = "metadata/expire_time_gmt", ExpirationTime = 54000, ExpirationType = RecordTimeFormat.Epoch)]
public sealed class AirQuality : I2Record
{
    /// <summary>
    ///     The response metadata extended with the record key.
    /// </summary>
    [XmlElement("metadata")]
    public AirQualityMetadata? Metadata { get; set; }

    /// <summary>
    ///     The air quality report for the date.
    /// </summary>
    [XmlElement("airqualityreport")]
    public AirQualityReport? Report { get; set; }
}
