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
///     A record of the current weather observed at a station.
/// </summary>
[DataRecord("CurrentObservations", "clientKey", ExpirationXPath = "observation/obs_time", ExpirationTime = 4500,
    ExpirationType = RecordTimeFormat.Epoch)]
public sealed class CurrentObservations : I2Record
{
    /// <summary>
    ///     The metadata returned with the observation.
    /// </summary>
    [XmlElement("metadata")]
    public GeocodeMetadata? Metadata { get; set; }

    /// <summary>
    ///     The current observation.
    /// </summary>
    [XmlElement("observation")]
    public Observation? Observation { get; set; }

    /// <summary>
    ///     The observation station identifier that keys the record.
    /// </summary>
    [XmlElement("clientKey")]
    public string? ClientKey { get; set; }
}
