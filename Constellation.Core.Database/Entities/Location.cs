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

using System.ComponentModel.DataAnnotations;

// ReSharper disable InconsistentNaming

namespace Constellation.Core.Database.Entities;

/// <summary>
///     A weather location imported from an <c>LFRecord</c> location database.
/// </summary>
/// <remarks>Optional properties are <see langword="null" /> when the source value is blank.</remarks>
public sealed class Location
{
    /// <summary>
    ///     Location type code. Cities use <c>1</c>.
    /// </summary>
    [StringLength(4)]
    public string LocType { get; init; } = "";

    /// <summary>
    ///     Country code.
    /// </summary>
    [StringLength(4)]
    public string CntryCd { get; init; } = "";

    /// <summary>
    ///     Location ID, unique per type and country.
    /// </summary>
    [StringLength(16)]
    public string LocId { get; init; } = "";

    /// <summary>
    ///     City name.
    /// </summary>
    [StringLength(64)]
    public string CityNm { get; init; } = "";

    /// <summary>
    ///     State code.
    /// </summary>
    [StringLength(8)]
    public string? StCd { get; init; }

    /// <summary>
    ///     Presentation name.
    /// </summary>
    [StringLength(64)]
    public string? PrsntNm { get; init; }

    /// <summary>
    ///     Presentation name from the <c>tPrsntNm</c> field.
    /// </summary>
    [StringLength(64)]
    public string? TPrsntNm { get; init; }

    /// <summary>
    ///     Presentation name from the <c>wrlsPrsntNm</c> field.
    /// </summary>
    [StringLength(64)]
    public string? WrlsPrsntNm { get; init; }

    /// <summary>
    ///     Latitude in degrees.
    /// </summary>
    public decimal? Lat { get; init; }

    /// <summary>
    ///     Longitude in degrees.
    /// </summary>
    public decimal? Long { get; init; }

    /// <summary>
    ///     Elevation, as supplied by the source.
    /// </summary>
    [StringLength(16)]
    public string? Elev { get; init; }

    /// <summary>
    ///     Co-op ID, the default client key for delivered weather records.
    /// </summary>
    [StringLength(16)]
    public string? CoopId { get; init; }

    /// <summary>
    ///     Primary observation station.
    /// </summary>
    [StringLength(16)]
    public string? ObsStn { get; init; }

    /// <summary>
    ///     Secondary observation station.
    /// </summary>
    [StringLength(16)]
    public string? SecObsStn { get; init; }

    /// <summary>
    ///     Tertiary observation station.
    /// </summary>
    [StringLength(16)]
    public string? TertObsStn { get; init; }

    /// <summary>
    ///     Primary TECCI station, preferred over <see cref="ObsStn" /> for current observations.
    /// </summary>
    [StringLength(16)]
    public string? PrimTecci { get; init; }

    /// <summary>
    ///     Secondary TECCI station.
    /// </summary>
    [StringLength(16)]
    public string? SecTecci { get; init; }

    /// <summary>
    ///     Tertiary TECCI station.
    /// </summary>
    [StringLength(16)]
    public string? TertTecci { get; init; }

    /// <summary>
    ///     Climatology station.
    /// </summary>
    [StringLength(16)]
    public string? CliStn { get; init; }

    /// <summary>
    ///     Offset from GMT.
    /// </summary>
    public decimal? GmtDiff { get; init; }

    /// <summary>
    ///     Time zone name.
    /// </summary>
    [StringLength(64)]
    public string? TmZnNm { get; init; }

    /// <summary>
    ///     Time zone abbreviation.
    /// </summary>
    [StringLength(8)]
    public string? TmZnAbbr { get; init; }

    /// <summary>
    ///     Daylight saving time indicator.
    /// </summary>
    [StringLength(4)]
    public string? DySTInd { get; init; }

    /// <summary>
    ///     Daylight saving adjustment. Delivered as zero outside of daylight saving time.
    /// </summary>
    public decimal? DySTAct { get; init; }

    /// <summary>
    ///     Regional satellite code.
    /// </summary>
    [StringLength(16)]
    public string? RegSat { get; init; }

    /// <summary>
    ///     County ID, used to match a Star's areas of interest.
    /// </summary>
    [StringLength(16)]
    public string? CntyId { get; init; }

    /// <summary>
    ///     County name.
    /// </summary>
    [StringLength(64)]
    public string? CntyNm { get; init; }

    /// <summary>
    ///     County FIPS code.
    /// </summary>
    [StringLength(16)]
    public string? CntyFips { get; init; }

    /// <summary>
    ///     Zone ID, used to match a Star's areas of interest.
    /// </summary>
    [StringLength(16)]
    public string? ZoneId { get; init; }

    /// <summary>
    ///     Zone name.
    /// </summary>
    [StringLength(160)]
    public string? ZoneNm { get; init; }

    /// <summary>
    ///     Active flag. Active locations use <c>1</c>.
    /// </summary>
    [StringLength(4)]
    public string? Active { get; init; }

    /// <summary>
    ///     Designated market area code.
    /// </summary>
    [StringLength(8)]
    public string? DmaCd { get; init; }

    /// <summary>
    ///     Location ID from the <c>zip2locId</c> field.
    /// </summary>
    [StringLength(16)]
    public string? Zip2LocId { get; init; }

    /// <summary>
    ///     The raw <c>clsRad</c> value.
    /// </summary>
    [StringLength(16)]
    public string? ClsRad { get; init; }

    /// <summary>
    ///     The raw <c>metRad</c> value.
    /// </summary>
    [StringLength(16)]
    public string? MetRad { get; init; }

    /// <summary>
    ///     The raw <c>ultRad</c> value.
    /// </summary>
    [StringLength(16)]
    public string? UltRad { get; init; }

    /// <summary>
    ///     The raw <c>ssRad</c> value.
    /// </summary>
    [StringLength(16)]
    public string? SsRad { get; init; }

    /// <summary>
    ///     The raw <c>lsRad</c> value.
    /// </summary>
    [StringLength(16)]
    public string? LsRad { get; init; }

    /// <summary>
    ///     Site ID.
    /// </summary>
    [StringLength(16)]
    public string? SiteId { get; init; }

    /// <summary>
    ///     Index ID.
    /// </summary>
    [StringLength(16)]
    public string? IdxId { get; init; }

    /// <summary>
    ///     Airport ID.
    /// </summary>
    [StringLength(16)]
    public string? ArptId { get; init; }

    /// <summary>
    ///     Marine zone ID.
    /// </summary>
    [StringLength(16)]
    public string? MrnZoneId { get; init; }

    /// <summary>
    ///     Pollen ID, the client key for delivered pollen records.
    /// </summary>
    [StringLength(16)]
    public string? PllnId { get; init; }

    /// <summary>
    ///     Ski ID.
    /// </summary>
    [StringLength(16)]
    public string? SkiId { get; init; }

    /// <summary>
    ///     Tide ID.
    /// </summary>
    [StringLength(16)]
    public string? TideId { get; init; }

    /// <summary>
    ///     EPA ID, used for air quality records.
    /// </summary>
    [StringLength(16)]
    public string? EpaId { get; init; }

    /// <summary>
    ///     WMO ID.
    /// </summary>
    [StringLength(16)]
    public string? WmoId { get; init; }

    /// <summary>
    ///     Composite key of the location.
    /// </summary>
    public LocationKey Key => new(this.LocType, this.CntryCd, this.LocId);
}
