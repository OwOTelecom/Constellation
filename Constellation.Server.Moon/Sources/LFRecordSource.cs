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

using System.Globalization;
using Constellation.Core.Database.Entities;
using Constellation.Core.Weather.Records;

// ReSharper disable InconsistentNaming

namespace Constellation.Server.Moon.Sources;

/// <summary>
///     Creates location records for all configured and national locations.
/// </summary>
public sealed class LFRecordSource : IRecordSource
{
    /// <inheritdoc />
    public TimeSpan Interval => TimeSpan.FromHours(1);

    /// <inheritdoc />
    public Type RecordType => typeof(LFRecord);

    /// <inheritdoc />
    public Task<IReadOnlyList<I2Record>> CollectAsync(StarLocations interests, CancellationToken cancellationToken)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        string processTime = now.ToString(DataRecordAttribute.DateFormat, CultureInfo.InvariantCulture);
        return Task.FromResult<IReadOnlyList<I2Record>>(
        [
            .. interests.All.UnionBy(interests.National, location => location.Key)
                .Select(location => CreateRecord(location, now, processTime)),
        ]);
    }

    private static LFRecord CreateRecord(Location location, DateTimeOffset now, string processTime) => new()
    {
        Header = new LFRecordHeader
        {
            LocType = location.LocType,
            LocId   = location.LocId,
            ProcTm  = processTime,
        },
        Data = new LFRecordData
        {
            CityNm      = location.CityNm,
            StCd        = location.StCd,
            PrsntNm     = location.PrsntNm,
            CntryCd     = location.CntryCd,
            CoopId      = location.CoopId,
            Lat         = location.Lat?.ToString(CultureInfo.InvariantCulture),
            Long        = location.Long?.ToString(CultureInfo.InvariantCulture),
            ObsStn      = location.ObsStn,
            SecObsStn   = location.SecObsStn,
            TertObsStn  = location.TertObsStn,
            GmtDiff     = location.GmtDiff?.ToString(CultureInfo.InvariantCulture),
            RegSat      = location.RegSat,
            CntyId      = location.CntyId,
            CntyNm      = location.CntyNm,
            ZoneId      = location.ZoneId,
            ZoneNm      = location.ZoneNm,
            CntyFips    = location.CntyFips,
            Active      = location.Active,
            DySTInd     = location.DySTInd,
            DmaCd       = location.DmaCd,
            Zip2LocId   = location.Zip2LocId,
            Elev        = location.Elev,
            CliStn      = location.CliStn,
            TmZnNm      = location.TmZnNm,
            TmZnAbbr    = location.TmZnAbbr,
            DySTAct     = DaylightAdjustment(location, now)?.ToString(CultureInfo.InvariantCulture),
            ClsRad      = location.ClsRad,
            MetRad      = location.MetRad,
            UltRad      = location.UltRad,
            SsRad       = location.SsRad,
            LsRad       = location.LsRad,
            SiteId      = location.SiteId,
            IdxId       = location.IdxId,
            PrimTecci   = location.PrimTecci,
            SecTecci    = location.SecTecci,
            TertTecci   = location.TertTecci,
            ArptId      = location.ArptId,
            MrnZoneId   = location.MrnZoneId,
            PllnId      = location.PllnId,
            SkiId       = location.SkiId,
            TideId      = location.TideId,
            EpaId       = location.EpaId,
            TPrsntNm    = location.TPrsntNm,
            WrlsPrsntNm = location.WrlsPrsntNm,
            WmoId       = location.WmoId,
        },
    };

    private static decimal? DaylightAdjustment(Location location, DateTimeOffset now) =>
        location is { DySTAct: > 0, TmZnNm: { } name } &&
        TimeZoneInfo.TryFindSystemTimeZoneById(name, out TimeZoneInfo? zone) &&
        !zone.IsDaylightSavingTime(now)
            ? 0.00m
            : location.DySTAct;
}
