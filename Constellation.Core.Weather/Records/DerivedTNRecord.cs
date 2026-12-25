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

// ReSharper disable InconsistentNaming

namespace Constellation.Core.Weather.Records;

/// <summary>
///     A traffic record for a single incident.
/// </summary>
[DataRecord("DerivedTNRecord", "incident/index", ExpirationXPath = "incident/process_time_gmt", ExpirationTime = 1200,
    ExpirationType = RecordTimeFormat.Epoch)]
public sealed class DerivedTNRecord : I2Record
{
    /// <summary>
    ///     The incident that the record describes.
    /// </summary>
    [XmlElement("incident")]
    public TrafficIncident? Incident { get; set; }
}

/// <summary>
///     A traffic incident and its effect on travel time.
/// </summary>
public sealed class TrafficIncident : ExtensibleElement
{
    /// <summary>
    ///     The incident identifier.
    /// </summary>
    [XmlElement("incident_id")]
    public string? IncidentId { get; set; }

    /// <summary>
    ///     The incident type.
    /// </summary>
    [XmlElement("type")]
    public string? Type { get; set; }

    /// <summary>
    ///     The incident severity.
    /// </summary>
    [XmlElement("svrty")]
    public string? Svrty { get; set; }

    /// <summary>
    ///     The event code.
    /// </summary>
    [XmlElement("event_cd")]
    public string? EventCd { get; set; }

    /// <summary>
    ///     The latitude of the incident.
    /// </summary>
    [XmlElement("lat")]
    public string? Lat { get; set; }

    /// <summary>
    ///     The longitude of the incident.
    /// </summary>
    [XmlElement("lon")]
    public string? Lon { get; set; }

    /// <summary>
    ///     The short description of the incident.
    /// </summary>
    [XmlElement("short_desc")]
    public string? ShortDesc { get; set; }

    /// <summary>
    ///     The <c>from_free_flow_mins</c> value, in minutes.
    /// </summary>
    [XmlElement("from_free_flow_mins")]
    public string? FromFreeFlowMins { get; set; }

    /// <summary>
    ///     The <c>from_typical_mins</c> value, in minutes.
    /// </summary>
    [XmlElement("from_typical_mins")]
    public string? FromTypicalMins { get; set; }

    /// <summary>
    ///     The <c>distance</c> value of the incident.
    /// </summary>
    [XmlElement("distance")]
    public string? Distance { get; set; }

    /// <summary>
    ///     The GMT start time.
    /// </summary>
    [XmlElement("start_time_gmt")]
    public string? StartTimeGmt { get; set; }

    /// <summary>
    ///     The start time, serialized as <c>startTime</c>.
    /// </summary>
    [XmlElement("startTime")]
    public string? StartTime { get; set; }

    /// <summary>
    ///     The end time, serialized as <c>endTime</c>.
    /// </summary>
    [XmlElement("endTime")]
    public string? EndTime { get; set; }

    /// <summary>
    ///     The GMT processing time as an epoch timestamp.
    /// </summary>
    [XmlElement("process_time_gmt")]
    public string? ProcessTimeGmt { get; set; }

    /// <summary>
    ///     The processing time, serialized as <c>procTm</c>.
    /// </summary>
    [XmlElement("procTm")]
    public string? ProcTm { get; set; }

    /// <summary>
    ///     The index that keys the record.
    /// </summary>
    [XmlElement("index")]
    public string? Index { get; set; }
}
