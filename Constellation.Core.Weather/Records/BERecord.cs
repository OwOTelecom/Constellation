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
///     An alert record from which a Star creates its headlines and bulletin crawls.
/// </summary>
[DataRecord("BERecord", "BEHdr/bEvent/eOfficeId", "BEHdr/bEvent/ePhenom", "BEHdr/bEvent/eSgnfcnc", "BEHdr/bEvent/eETN")]
public sealed class BERecord : I2Record
{
    /// <summary>
    ///     The value of elements that are part of the record but not used.
    /// </summary>
    public const string NotUsed = "N/A";

    /// <summary>
    ///     The record identifier.
    /// </summary>
    [XmlAttribute("id")]
    public string? Id { get; set; } = "0000";

    /// <summary>
    ///     The key that identifies the record, made of the area, event and office.
    /// </summary>
    [XmlAttribute("locationKey")]
    public string? LocationKey { get; set; }

    /// <summary>
    ///     The <c>isWxscan</c> flag, <c>0</c> by default.
    /// </summary>
    [XmlAttribute("isWxscan")]
    public string? IsWxscan { get; set; } = "0";

    /// <summary>
    ///     The raw <c>action</c> value.
    /// </summary>
    [XmlElement("action")]
    public string? Action { get; set; } = NotUsed;

    /// <summary>
    ///     The header that identifies the event and its areas.
    /// </summary>
    [XmlElement("BEHdr")]
    public BERecordHeader? Header { get; set; }

    /// <summary>
    ///     The headline and text of the alert.
    /// </summary>
    [XmlElement("BEData")]
    public BERecordData? Data { get; set; }

    /// <summary>
    ///     The same key as <see cref="LocationKey" />.
    /// </summary>
    [XmlElement("clientKey")]
    public string? ClientKey { get; set; }
}

/// <summary>
///     The header of a <see cref="BERecord" />.
/// </summary>
public sealed class BERecordHeader : ExtensibleElement
{
    /// <summary>
    ///     The identifier of the source product.
    /// </summary>
    [XmlElement("bPIL")]
    public string? Pil { get; set; }

    /// <summary>
    ///     The WMO header of the source product.
    /// </summary>
    [XmlElement("bWMOHdr")]
    public string? WmoHdr { get; set; } = BERecord.NotUsed;

    /// <summary>
    ///     The alert event.
    /// </summary>
    [XmlElement("bEvent")]
    public BERecordEvent? Event { get; set; }

    /// <summary>
    ///     The affected areas.
    /// </summary>
    [XmlElement("bLocations")]
    public BERecordLocation[]? Locations { get; set; }

    /// <summary>
    ///     The identifier of the alert segment.
    /// </summary>
    [XmlElement("bSgmntChksum")]
    public string? SgmntChksum { get; set; }

    /// <summary>
    ///     The UTC time at which the alert was processed, to the second.
    /// </summary>
    [XmlElement("procTm")]
    public string? ProcTm { get; set; }
}

/// <summary>
///     The event of a <see cref="BERecord" />.
/// </summary>
public sealed class BERecordEvent : ExtensibleElement
{
    /// <summary>
    ///     The action to take for the event.
    /// </summary>
    [XmlElement("eActionCd")]
    public BERecordAction? ActionCd { get; set; }

    /// <summary>
    ///     The issuing office.
    /// </summary>
    [XmlElement("eOfficeId")]
    public BERecordOffice? OfficeId { get; set; }

    /// <summary>
    ///     The phenomena code.
    /// </summary>
    [XmlElement("ePhenom")]
    public string? Phenom { get; set; }

    /// <summary>
    ///     The significance code.
    /// </summary>
    [XmlElement("eSgnfcnc")]
    public string? Sgnfcnc { get; set; }

    /// <summary>
    ///     The event tracking number, which must be numeric.
    /// </summary>
    [XmlElement("eETN")]
    public string? Etn { get; set; }

    /// <summary>
    ///     The description of the event.
    /// </summary>
    [XmlElement("eDesc")]
    public string? Desc { get; set; }

    /// <summary>
    ///     The UTC time at which the event starts, to the minute.
    /// </summary>
    [XmlElement("eStTmUTC")]
    public string? StTmUtc { get; set; } = BERecord.NotUsed;

    /// <summary>
    ///     The UTC time at which the event ends, to the minute.
    /// </summary>
    [XmlElement("eEndTmUTC")]
    public string? EndTmUtc { get; set; }

    /// <summary>
    ///     The severity code.
    /// </summary>
    [XmlElement("eSvrty")]
    public string? Svrty { get; set; }

    /// <summary>
    ///     The raw <c>eTWCIId</c> value.
    /// </summary>
    [XmlElement("eTWCIId")]
    public string? TwciId { get; set; } = BERecord.NotUsed;

    /// <summary>
    ///     The UTC time at which the alert expires, to the minute.
    /// </summary>
    [XmlElement("eExpTmUTC")]
    public string? ExpTmUtc { get; set; }
}

/// <summary>
///     The action of a <see cref="BERecordEvent" />.
/// </summary>
public sealed class BERecordAction : ExtensibleElement
{
    /// <summary>
    ///     The message type code of the alert.
    /// </summary>
    [XmlAttribute("eActionPriority")]
    public string? ActionPriority { get; set; }

    /// <summary>
    ///     The action code, such as <c>NEW</c>, <c>CON</c> or <c>REM</c>.
    /// </summary>
    [XmlText]
    public string? Value { get; set; }
}

/// <summary>
///     The office that issued a <see cref="BERecordEvent" />.
/// </summary>
public sealed class BERecordOffice : ExtensibleElement
{
    /// <summary>
    ///     The name of the office.
    /// </summary>
    [XmlAttribute("eOfficeNm")]
    public string? OfficeNm { get; set; }

    /// <summary>
    ///     The office code.
    /// </summary>
    [XmlText]
    public string? Value { get; set; }
}

/// <summary>
///     An area affected by a <see cref="BERecord" />.
/// </summary>
public sealed class BERecordLocation : ExtensibleElement
{
    /// <summary>
    ///     The county or zone.
    /// </summary>
    [XmlElement("bLocCd")]
    public BERecordArea? LocCd { get; set; }

    /// <summary>
    ///     The state.
    /// </summary>
    [XmlElement("bStCd")]
    public BERecordState? StCd { get; set; }

    /// <summary>
    ///     The UTC offset of the area.
    /// </summary>
    [XmlElement("bUTCDiff")]
    public string? UtcDiff { get; set; } = BERecord.NotUsed;

    /// <summary>
    ///     The time zone abbreviation of the area.
    /// </summary>
    [XmlElement("bTzAbbrv")]
    public string? TzAbbrv { get; set; } = BERecord.NotUsed;

    /// <summary>
    ///     The country code of the area.
    /// </summary>
    [XmlElement("bCntryCd")]
    public string? CntryCd { get; set; } = BERecord.NotUsed;
}

/// <summary>
///     The county or zone of a <see cref="BERecordLocation" />.
/// </summary>
public sealed class BERecordArea : ExtensibleElement
{
    /// <summary>
    ///     The name of the area.
    /// </summary>
    [XmlAttribute("bLoc")]
    public string? Loc { get; set; }

    /// <summary>
    ///     The area type, <c>C</c> for a county or <c>Z</c> for a zone.
    /// </summary>
    [XmlAttribute("bLocTyp")]
    public string? LocTyp { get; set; }

    /// <summary>
    ///     The county or zone code.
    /// </summary>
    [XmlText]
    public string? Value { get; set; }
}

/// <summary>
///     The state of a <see cref="BERecordLocation" />.
/// </summary>
public sealed class BERecordState : ExtensibleElement
{
    /// <summary>
    ///     The name of the state.
    /// </summary>
    [XmlAttribute("bSt")]
    public string? St { get; set; }

    /// <summary>
    ///     The state code.
    /// </summary>
    [XmlText]
    public string? Value { get; set; }
}

/// <summary>
///     The content of a <see cref="BERecord" />.
/// </summary>
public sealed class BERecordData : ExtensibleElement
{
    /// <summary>
    ///     The UTC time at which the alert was issued, to the minute.
    /// </summary>
    [XmlElement("bIssueTmUTC")]
    public string? IssueTmUtc { get; set; }

    /// <summary>
    ///     The headline of the alert.
    /// </summary>
    [XmlElement("bHdln")]
    public BERecordHeadline? Hdln { get; set; }

    /// <summary>
    ///     The raw <c>bParameter</c> value.
    /// </summary>
    [XmlElement("bParameter")]
    public string? Parameter { get; set; } = BERecord.NotUsed;

    /// <summary>
    ///     The full text of the alert.
    /// </summary>
    [XmlElement("bNarrTxt")]
    public BERecordNarrative? NarrTxt { get; set; }

    /// <summary>
    ///     The raw <c>bSrchRslt</c> value.
    /// </summary>
    [XmlElement("bSrchRslt")]
    public string? SrchRslt { get; set; } = BERecord.NotUsed;
}

/// <summary>
///     The headline of a <see cref="BERecord" />.
/// </summary>
public sealed class BERecordHeadline : ExtensibleElement
{
    /// <summary>
    ///     The headline text.
    /// </summary>
    [XmlElement("bHdlnTxt")]
    public string? HdlnTxt { get; set; }

    /// <summary>
    ///     The vocal code, or an empty string when the alert has none.
    /// </summary>
    [XmlElement("bVocHdlnCd")]
    public string? VocHdlnCd { get; set; }
}

/// <summary>
///     The full text of a <see cref="BERecord" />.
/// </summary>
public sealed class BERecordNarrative : ExtensibleElement
{
    /// <summary>
    ///     The language of the text, <c>en-US</c> by default.
    /// </summary>
    [XmlAttribute("bNarrTxtLang")]
    public string? NarrTxtLang { get; set; } = "en-US";

    /// <summary>
    ///     The lines of text.
    /// </summary>
    [XmlElement("bLn")]
    public string[]? Ln { get; set; }
}
