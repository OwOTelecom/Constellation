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
///     A record holding the bulletins to crawl for active alerts.
/// </summary>
[DataRecord("BulletinCrawls", "@key", ExpirationXPath = "@expiration", ExpirationTime = 0,
    ExpirationType = RecordTimeFormat.Utc)]
public sealed class BulletinCrawls : I2Record
{
    /// <summary>
    ///     The key that identifies the record, <c>active</c> by default.
    /// </summary>
    [XmlAttribute("key")]
    public string? Key { get; set; } = "active";

    /// <summary>
    ///     The UTC time at which the record expires.
    /// </summary>
    [XmlAttribute("expiration")]
    public string? Expiration { get; set; }

    /// <summary>
    ///     The bulletins in display order, highest priority first.
    /// </summary>
    [XmlElement("Bulletin")]
    public Bulletin[]? Bulletins { get; set; }
}

/// <summary>
///     A crawl bulletin for a single alert.
/// </summary>
public sealed class Bulletin : ExtensibleElement
{
    /// <summary>
    ///     The zero-based position of the bulletin.
    /// </summary>
    [XmlAttribute("index")]
    public int Index { get; set; }

    /// <summary>
    ///     The description of the alert event.
    /// </summary>
    [XmlElement("Label")]
    public string? Label { get; set; }

    /// <summary>
    ///     The full crawl text.
    /// </summary>
    [XmlElement("Text")]
    public string? Text { get; set; }

    /// <summary>
    ///     The visual style number of the crawl.
    /// </summary>
    [XmlElement("VisualStyle")]
    public int VisualStyle { get; set; }

    /// <summary>
    ///     The audio style number of the crawl.
    /// </summary>
    [XmlElement("AudioStyle")]
    public int AudioStyle { get; set; }

    /// <summary>
    ///     The alert priority, where higher values come first.
    /// </summary>
    [XmlElement("Priority")]
    public int Priority { get; set; }

    /// <summary>
    ///     The phenomena code of the alert.
    /// </summary>
    [XmlElement("Phenomena")]
    public string? Phenomena { get; set; }

    /// <summary>
    ///     The significance code of the alert.
    /// </summary>
    [XmlElement("Significance")]
    public string? Significance { get; set; }

    /// <summary>
    ///     The text-to-speech audio clip.
    /// </summary>
    [XmlElement("TtsAudioClip")]
    public string? TtsAudioClip { get; set; }

    /// <summary>
    ///     The length of the text-to-speech audio clip, in seconds.
    /// </summary>
    [XmlElement("TtsAudioClipSeconds")]
    public string? TtsAudioClipSeconds { get; set; }
}
