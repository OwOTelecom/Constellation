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
using JetBrains.Annotations;

namespace Constellation.Core.Weather.Records;

/// <summary>
///     A headline record for an active alert.
/// </summary>
[DataRecord("Headline", "key", ExpirationXPath = "expiration", ExpirationTime = 0, ExpirationType = RecordTimeFormat.Utc)]
public sealed class Headline : I2Record
{
    /// <summary>
    ///     The zero-based position of the headline, which keys the record.
    /// </summary>
    [XmlElement("key")]
    public string? Key { get; set; }

    /// <summary>
    ///     The UTC time at which the alert was processed.
    /// </summary>
    [XmlElement("procTm")]
    public string? ProcTm { get; set; }

    /// <summary>
    ///     The headline text, or <see langword="null" /> for an empty placeholder.
    /// </summary>
    [XmlElement("text")]
    public string? Text { get; set; }

    /// <summary>
    ///     The UTC time at which the headline expires.
    /// </summary>
    [XmlElement("expiration")]
    public string? Expiration { get; set; }

    /// <summary>
    ///     The vocal code, or <see langword="null" /> when the alert has none.
    /// </summary>
    [XmlElement("vocalCd")]
    public string? VocalCd { get; set; }

    /// <summary>
    ///     The headline priority, where higher values come first.
    /// </summary>
    [XmlElement("priority")]
    public int Priority { get; set; }

    /// <summary>
    ///     The phenomena code of the alert.
    /// </summary>
    [XmlElement("phenomena")]
    public string? Phenomena { get; set; }

    /// <summary>
    ///     The significance code of the alert.
    /// </summary>
    [XmlElement("significance")]
    public string? Significance { get; set; }

    /// <summary>
    ///     The vocal sequence, or <see langword="null" /> when the alert has no vocal code.
    /// </summary>
    [XmlElement("vocalSeq")]
    public HeadlineVocalSequence? VocalSeq { get; set; }
}

/// <summary>
///     The vocal sequence played for a <see cref="Headline" />.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class HeadlineVocalSequence : ExtensibleElement
{
    /// <summary>
    ///     The audio sequence to play.
    /// </summary>
    [XmlElement("audioSeq")]
    public HeadlineAudioSequence? AudioSeq { get; set; }
}

/// <summary>
///     An audio sequence within a <see cref="HeadlineVocalSequence" />.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class HeadlineAudioSequence : ExtensibleElement
{
    /// <summary>
    ///     The code of the audio sequence.
    /// </summary>
    [XmlAttribute("code")]
    public string? Code { get; set; }

    /// <summary>
    ///     The audio clip to play.
    /// </summary>
    [XmlElement("audioClip")]
    public HeadlineAudioClip? AudioClip { get; set; }
}

/// <summary>
///     An audio clip within a <see cref="HeadlineAudioSequence" />.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class HeadlineAudioClip : ExtensibleElement
{
    /// <summary>
    ///     The path of the audio file.
    /// </summary>
    [XmlAttribute("path")]
    public string? Path { get; set; }
}
