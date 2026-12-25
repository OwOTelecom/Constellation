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
///     A record describing a location and its related stations and zones.
/// </summary>
[DataRecord("LFRecord", "LFHdr/locType", "LFData/cntryCd", "LFHdr/locId")]
public sealed class LFRecord : I2Record
{
    /// <summary>
    ///     The header that identifies the location.
    /// </summary>
    [XmlElement("LFHdr")]
    public LFRecordHeader? Header { get; set; }

    /// <summary>
    ///     The details of the location.
    /// </summary>
    [XmlElement("LFData")]
    public LFRecordData? Data { get; set; }
}

/// <summary>
///     The header of an <see cref="LFRecord" />.
/// </summary>
public sealed class LFRecordHeader : ExtensibleElement
{
    /// <summary>
    ///     The location type, where <c>1</c> is a city.
    /// </summary>
    [XmlElement("locType")]
    public string? LocType { get; set; }

    /// <summary>
    ///     The location identifier.
    /// </summary>
    [XmlElement("locId")]
    public string? LocId { get; set; }

    /// <summary>
    ///     The UTC time at which the record was created.
    /// </summary>
    [XmlElement("procTm")]
    public string? ProcTm { get; set; }
}

/// <summary>
///     The details of the location in an <see cref="LFRecord" />.
/// </summary>
public sealed class LFRecordData : ExtensibleElement
{
    /// <summary>
    ///     The city name.
    /// </summary>
    [XmlElement("cityNm")]
    public string? CityNm { get; set; }

    /// <summary>
    ///     The state code.
    /// </summary>
    [XmlElement("stCd")]
    public string? StCd { get; set; }

    /// <summary>
    ///     The location name from <c>prsntNm</c>.
    /// </summary>
    [XmlElement("prsntNm")]
    public string? PrsntNm { get; set; }

    /// <summary>
    ///     The country code, which forms part of the record key.
    /// </summary>
    [XmlElement("cntryCd")]
    public string? CntryCd { get; set; }

    /// <summary>
    ///     The <c>coopId</c> identifier, which keys forecast records.
    /// </summary>
    [XmlElement("coopId")]
    public string? CoopId { get; set; }

    /// <summary>
    ///     The latitude.
    /// </summary>
    [XmlElement("lat")]
    public string? Lat { get; set; }

    /// <summary>
    ///     The longitude.
    /// </summary>
    [XmlElement("long")]
    public string? Long { get; set; }

    /// <summary>
    ///     The primary observation station.
    /// </summary>
    [XmlElement("obsStn")]
    public string? ObsStn { get; set; }

    /// <summary>
    ///     The secondary observation station.
    /// </summary>
    [XmlElement("secObsStn")]
    public string? SecObsStn { get; set; }

    /// <summary>
    ///     The tertiary observation station.
    /// </summary>
    [XmlElement("tertObsStn")]
    public string? TertObsStn { get; set; }

    /// <summary>
    ///     The offset from GMT.
    /// </summary>
    [XmlElement("gmtDiff")]
    public string? GmtDiff { get; set; }

    /// <summary>
    ///     The raw <c>regSat</c> value.
    /// </summary>
    [XmlElement("regSat")]
    public string? RegSat { get; set; }

    /// <summary>
    ///     The county identifier.
    /// </summary>
    [XmlElement("cntyId")]
    public string? CntyId { get; set; }

    /// <summary>
    ///     The county name.
    /// </summary>
    [XmlElement("cntyNm")]
    public string? CntyNm { get; set; }

    /// <summary>
    ///     The zone identifier.
    /// </summary>
    [XmlElement("zoneId")]
    public string? ZoneId { get; set; }

    /// <summary>
    ///     The zone name.
    /// </summary>
    [XmlElement("zoneNm")]
    public string? ZoneNm { get; set; }

    /// <summary>
    ///     The county FIPS code.
    /// </summary>
    [XmlElement("cntyFips")]
    public string? CntyFips { get; set; }

    /// <summary>
    ///     The active flag, where <c>1</c> is active.
    /// </summary>
    [XmlElement("active")]
    public string? Active { get; set; }

    /// <summary>
    ///     The daylight saving time indicator.
    /// </summary>
    [XmlElement("dySTInd")]
    public string? DySTInd { get; set; }

    /// <summary>
    ///     The DMA code.
    /// </summary>
    [XmlElement("dmaCd")]
    public string? DmaCd { get; set; }

    /// <summary>
    ///     The raw <c>zip2locId</c> value.
    /// </summary>
    [XmlElement("zip2locId")]
    public string? Zip2LocId { get; set; }

    /// <summary>
    ///     The elevation.
    /// </summary>
    [XmlElement("elev")]
    public string? Elev { get; set; }

    /// <summary>
    ///     The climatology station.
    /// </summary>
    [XmlElement("cliStn")]
    public string? CliStn { get; set; }

    /// <summary>
    ///     The time zone name.
    /// </summary>
    [XmlElement("tmZnNm")]
    public string? TmZnNm { get; set; }

    /// <summary>
    ///     The time zone abbreviation.
    /// </summary>
    [XmlElement("tmZnAbbr")]
    public string? TmZnAbbr { get; set; }

    /// <summary>
    ///     The daylight saving time adjustment, or zero when it is not in effect.
    /// </summary>
    [XmlElement("dySTAct")]
    public string? DySTAct { get; set; }

    /// <summary>
    ///     The raw <c>clsRad</c> value.
    /// </summary>
    [XmlElement("clsRad")]
    public string? ClsRad { get; set; }

    /// <summary>
    ///     The raw <c>metRad</c> value.
    /// </summary>
    [XmlElement("metRad")]
    public string? MetRad { get; set; }

    /// <summary>
    ///     The raw <c>ultRad</c> value.
    /// </summary>
    [XmlElement("ultRad")]
    public string? UltRad { get; set; }

    /// <summary>
    ///     The raw <c>ssRad</c> value.
    /// </summary>
    [XmlElement("ssRad")]
    public string? SsRad { get; set; }

    /// <summary>
    ///     The raw <c>lsRad</c> value.
    /// </summary>
    [XmlElement("lsRad")]
    public string? LsRad { get; set; }

    /// <summary>
    ///     The site identifier.
    /// </summary>
    [XmlElement("siteId")]
    public string? SiteId { get; set; }

    /// <summary>
    ///     The raw <c>idxId</c> value.
    /// </summary>
    [XmlElement("idxId")]
    public string? IdxId { get; set; }

    /// <summary>
    ///     The primary TECCI station, preferred over <see cref="ObsStn" /> for current observations.
    /// </summary>
    [XmlElement("primTecci")]
    public string? PrimTecci { get; set; }

    /// <summary>
    ///     The secondary TECCI station.
    /// </summary>
    [XmlElement("secTecci")]
    public string? SecTecci { get; set; }

    /// <summary>
    ///     The tertiary TECCI station.
    /// </summary>
    [XmlElement("tertTecci")]
    public string? TertTecci { get; set; }

    /// <summary>
    ///     The airport identifier.
    /// </summary>
    [XmlElement("arptId")]
    public string? ArptId { get; set; }

    /// <summary>
    ///     The marine zone identifier.
    /// </summary>
    [XmlElement("mrnZoneId")]
    public string? MrnZoneId { get; set; }

    /// <summary>
    ///     The pollen identifier, which keys <see cref="PollenForecast" /> records.
    /// </summary>
    [XmlElement("pllnId")]
    public string? PllnId { get; set; }

    /// <summary>
    ///     The ski identifier.
    /// </summary>
    [XmlElement("skiId")]
    public string? SkiId { get; set; }

    /// <summary>
    ///     The tide identifier.
    /// </summary>
    [XmlElement("tideId")]
    public string? TideId { get; set; }

    /// <summary>
    ///     The air quality area identifier, which keys <see cref="AirQuality" /> records.
    /// </summary>
    [XmlElement("epaId")]
    public string? EpaId { get; set; }

    /// <summary>
    ///     The location name from <c>tPrsntNm</c>.
    /// </summary>
    [XmlElement("tPrsntNm")]
    public string? TPrsntNm { get; set; }

    /// <summary>
    ///     The location name from <c>wrlsPrsntNm</c>.
    /// </summary>
    [XmlElement("wrlsPrsntNm")]
    public string? WrlsPrsntNm { get; set; }

    /// <summary>
    ///     The WMO identifier.
    /// </summary>
    [XmlElement("wmoId")]
    public string? WmoId { get; set; }
}
