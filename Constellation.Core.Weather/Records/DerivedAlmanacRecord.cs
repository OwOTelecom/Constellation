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

namespace Constellation.Core.Weather.Records;

/// <summary>
///     A record of sun and moon times for a series of days.
/// </summary>
[DataRecord("DerivedAlmanacRecord", "DFHdr/key", ExpirationXPath = "DFHdr/procTm", ExpirationTime = 691200,
    ExpirationType = RecordTimeFormat.Eastern)]
public sealed class DerivedAlmanacRecord : I2Record
{
    /// <summary>
    ///     The header that keys the record.
    /// </summary>
    [XmlElement("DFHdr")]
    public DerivedAlmanacHeader? Header { get; set; }

    /// <summary>
    ///     The almanac data for each day.
    /// </summary>
    [XmlElement("AlmanacData")]
    public DerivedAlmanacDay[]? Days { get; set; }
}

/// <summary>
///     The header of a <see cref="DerivedAlmanacRecord" />.
/// </summary>
public sealed class DerivedAlmanacHeader : ExtensibleElement
{
    /// <summary>
    ///     The key that identifies the record.
    /// </summary>
    [XmlElement("key")]
    public string? Key { get; set; }

    /// <summary>
    ///     The Eastern time at which the record was processed.
    /// </summary>
    [XmlElement("procTm")]
    public string? ProcTm { get; set; }
}

/// <summary>
///     The sun and moon data for one day.
/// </summary>
public sealed class DerivedAlmanacDay : ExtensibleElement
{
    /// <summary>
    ///     The raw <c>locValDay</c> value.
    /// </summary>
    [XmlAttribute("locValDay")]
    public string? LocValDay { get; set; }

    /// <summary>
    ///     The date of the almanac data.
    /// </summary>
    [XmlAttribute("date")]
    public string? Date { get; set; }

    /// <summary>
    ///     The sunrise time.
    /// </summary>
    [XmlElement("sunrise")]
    public string? Sunrise { get; set; }

    /// <summary>
    ///     The sunset time.
    /// </summary>
    [XmlElement("sunset")]
    public string? Sunset { get; set; }

    /// <summary>
    ///     The moonrise time.
    /// </summary>
    [XmlElement("moonrise")]
    public string? Moonrise { get; set; }

    /// <summary>
    ///     The moonset time.
    /// </summary>
    [XmlElement("moonset")]
    public string? Moonset { get; set; }

    /// <summary>
    ///     The moon phases listed for the day.
    /// </summary>
    [XmlArray("MoonPhases")]
    [XmlArrayItem("MoonPhase")]
    public DerivedAlmanacMoonPhase[]? MoonPhases { get; set; }
}

/// <summary>
///     A moon phase and its date.
/// </summary>
public sealed class DerivedAlmanacMoonPhase : ExtensibleElement
{
    /// <summary>
    ///     The date of the moon phase.
    /// </summary>
    [XmlElement("date")]
    public string? Date { get; set; }

    /// <summary>
    ///     The icon for the moon phase.
    /// </summary>
    [XmlElement("icon")]
    public string? Icon { get; set; }

    /// <summary>
    ///     The moon phase.
    /// </summary>
    [XmlElement("phase")]
    public string? Phase { get; set; }
}
