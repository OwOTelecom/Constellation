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
using Constellation.Core.Database;
using Constellation.Core.Database.Entities;
using Constellation.Server.Moon.Configuration;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Constellation.Server.Moon.Locations;

/// <summary>
///     Imports locations from a SQLite database.
/// </summary>
/// <param name="factory">Creates the database contexts.</param>
/// <param name="options">The configured options.</param>
/// <param name="environment">Provides the content root for relative paths.</param>
public sealed class LocationImporter
    (IDbContextFactory<DatabaseContext> factory, IOptions<MoonOptions> options, IHostEnvironment environment)
{
    private const string ActiveLocation = "1";

    private static readonly ILogger Log = Serilog.Log.ForContext<LocationImporter>();

    /// <summary>
    ///     Imports the configured location database when no locations exist yet.
    /// </summary>
    /// <param name="cancellationToken">Cancels the import.</param>
    /// <returns>A task that completes when the import is done or was skipped.</returns>
    /// <remarks>A missing path or file is logged and skipped. Active locations win over inactive duplicates.</remarks>
    public async Task ImportIfEmptyAsync(CancellationToken cancellationToken)
    {
        await using DatabaseContext db = await factory.CreateDbContextAsync(cancellationToken);
        if (await db.Locations.AnyAsync(cancellationToken)) return;

        if (options.Value.Locations.Path is not { Length: > 0 } configured)
        {
            Log.Warning("No locations exist and no location database is configured, delivering no weather data");
            return;
        }

        string path = Path.Combine(environment.ContentRootPath, configured);
        if (!File.Exists(path))
        {
            Log.Warning("Location database {Path} not found, delivering no weather data", path);
            return;
        }

        IReadOnlyCollection<Location> locations = await ReadAsync(path, cancellationToken);
        await using IDbContextTransaction transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        foreach (Location[] batch in locations.Chunk(5000))
        {
            db.Locations.AddRange(batch);
            await db.SaveChangesAsync(cancellationToken);
            db.ChangeTracker.Clear();
        }

        await transaction.CommitAsync(cancellationToken);
        Log.Information("Imported {Locations} locations from {Path}", locations.Count, path);
    }

    private static Location Read(SqliteDataReader reader)
    {
        return new Location
        {
            LocType     = Text("locType") ?? "",
            CntryCd     = Text("cntryCd") ?? "",
            LocId       = Text("locId") ?? "",
            CityNm      = Text("cityNm") ?? "",
            StCd        = Text("stCd"),
            PrsntNm     = Text("prsntNm"),
            TPrsntNm    = Text("tPrsntNm"),
            WrlsPrsntNm = Text("wrlsPrsntNm"),
            Lat         = Number("lat"),
            Long        = Number("long"),
            Elev        = Text("elev"),
            CoopId      = Text("coopId"),
            ObsStn      = Text("obsStn"),
            SecObsStn   = Text("secObsStn"),
            TertObsStn  = Text("tertObsStn"),
            PrimTecci   = Text("primTecci"),
            SecTecci    = Text("secTecci"),
            TertTecci   = Text("tertTecci"),
            CliStn      = Text("cliStn"),
            GmtDiff     = Number("gmtDiff"),
            TmZnNm      = Text("tmZnNm"),
            TmZnAbbr    = Text("tmZnAbbr"),
            DySTInd     = Text("dySTInd"),
            DySTAct     = Number("dySTAct"),
            RegSat      = Text("regSat"),
            CntyId      = Text("cntyId"),
            CntyNm      = Text("cntyNm"),
            CntyFips    = Text("cntyFips"),
            ZoneId      = Text("zoneId"),
            ZoneNm      = Text("zoneNm"),
            Active      = Text("active"),
            DmaCd       = Text("dmaCd"),
            Zip2LocId   = Text("zip2locId"),
            ClsRad      = Text("clsRad"),
            MetRad      = Text("metRad"),
            UltRad      = Text("ultRad"),
            SsRad       = Text("ssRad"),
            LsRad       = Text("lsRad"),
            SiteId      = Text("siteId"),
            IdxId       = Text("idxId"),
            ArptId      = Text("arptId"),
            MrnZoneId   = Text("mrnZoneId"),
            PllnId      = Text("pllnId"),
            SkiId       = Text("skiId"),
            TideId      = Text("tideId"),
            EpaId       = Text("epaId"),
            WmoId       = Text("wmoId"),
        };

        string? Text(string column) => reader[column] is string text && text.Trim() is { Length: > 0 } value
            ? value
            : null;

        decimal? Number(string column) =>
            decimal.TryParse(Text(column), NumberStyles.Float, CultureInfo.InvariantCulture, out decimal value)
                ? value
                : null;
    }

    private static async Task<IReadOnlyCollection<Location>> ReadAsync(string path, CancellationToken cancellationToken)
    {
        await using SqliteConnection connection = new(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode       = SqliteOpenMode.ReadOnly,
            Pooling    = false,
        }.ToString());
        await connection.OpenAsync(cancellationToken);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM LFRecord";
        await using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        Dictionary<LocationKey, Location> locations = [];
        while (await reader.ReadAsync(cancellationToken))
        {
            Location location = Read(reader);
            if (!locations.TryAdd(location.Key, location) &&
                location.Active == ActiveLocation &&
                locations[location.Key].Active != ActiveLocation)
                locations[location.Key] = location;
        }

        return locations.Values;
    }
}
