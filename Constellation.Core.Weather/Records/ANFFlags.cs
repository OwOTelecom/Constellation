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
///     An <c>ANFFlags</c> record.
/// </summary>
[DataRecord("ANFFlags", "Key", ExpirationXPath = "procTm", ExpirationTime = 43200,
    ExpirationType = RecordTimeFormat.Local)]
public sealed class ANFFlags : I2Record
{
    /// <summary>
    ///     The key that identifies the record.
    /// </summary>
    [XmlElement("Key")]
    public string? Key { get; set; }

    /// <summary>
    ///     The <c>LocalSevereEnabled</c> flag.
    /// </summary>
    [XmlElement("LocalSevereEnabled")]
    public string? LocalSevereEnabled { get; set; }

    /// <summary>
    ///     The <c>SuppressionEnabled</c> flag.
    /// </summary>
    [XmlElement("SuppressionEnabled")]
    public string? SuppressionEnabled { get; set; }

    /// <summary>
    ///     The <c>DisplayMode</c> value.
    /// </summary>
    [XmlElement("DisplayMode")]
    public string? DisplayMode { get; set; }

    /// <summary>
    ///     The local time at which the record was processed.
    /// </summary>
    [XmlElement("procTm")]
    public string? ProcTm { get; set; }
}
