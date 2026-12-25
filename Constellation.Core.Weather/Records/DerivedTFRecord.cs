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
///     A traffic flow record for a key route.
/// </summary>
[DataRecord("DerivedTFRecord", "key_route/key_rte_id", ExpirationXPath = "key_route/process_time_gmt", ExpirationTime = 1200,
    ExpirationType = RecordTimeFormat.Epoch)]
public sealed class DerivedTFRecord : I2Record
{
    /// <summary>
    ///     The key route that the record describes.
    /// </summary>
    [XmlElement("key_route")]
    public TrafficKeyRoute? KeyRoute { get; set; }
}

/// <summary>
///     The travel conditions on a key route.
/// </summary>
public sealed class TrafficKeyRoute : ExtensibleElement
{
    /// <summary>
    ///     The key route identifier that keys the record.
    /// </summary>
    [XmlElement("key_rte_id")]
    public string? KeyRteId { get; set; }

    /// <summary>
    ///     The identifier of the key route in the reverse direction.
    /// </summary>
    [XmlElement("reverse_key_rte_id")]
    public string? ReverseKeyRteId { get; set; }

    /// <summary>
    ///     The name of the start point.
    /// </summary>
    [XmlElement("strt_pt_name")]
    public string? StrtPtName { get; set; }

    /// <summary>
    ///     The name of the end point.
    /// </summary>
    [XmlElement("end_pt_name")]
    public string? EndPtName { get; set; }

    /// <summary>
    ///     The route type.
    /// </summary>
    [XmlElement("rte_type")]
    public string? RteType { get; set; }

    /// <summary>
    ///     The route name.
    /// </summary>
    [XmlElement("rte_name")]
    public string? RteName { get; set; }

    /// <summary>
    ///     The route direction.
    /// </summary>
    [XmlElement("dir")]
    public string? Dir { get; set; }

    /// <summary>
    ///     The travel time, in minutes.
    /// </summary>
    [XmlElement("trvl_time_mins")]
    public string? TrvlTimeMins { get; set; }

    /// <summary>
    ///     The travel time without congestion, in minutes.
    /// </summary>
    [XmlElement("uncongested_trvl_time_mins")]
    public string? UncongestedTrvlTimeMins { get; set; }

    /// <summary>
    ///     The <c>abnormality_mins</c> value, in minutes.
    /// </summary>
    [XmlElement("abnormality_mins")]
    public string? AbnormalityMins { get; set; }

    /// <summary>
    ///     The average speed.
    /// </summary>
    [XmlElement("avg_spd")]
    public string? AvgSpd { get; set; }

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
}
