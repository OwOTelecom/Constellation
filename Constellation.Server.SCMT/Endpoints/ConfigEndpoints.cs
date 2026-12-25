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

using Constellation.Server.SCMT.Auth;
using Constellation.Server.SCMT.Services;

namespace Constellation.Server.SCMT.Endpoints;

/// <summary>
///     The endpoints that export headend configs.
/// </summary>
public static class ConfigEndpoints
{
    /// <summary>
    ///     Maps the administrator endpoints for exporting one or all configs as a ZIP.
    /// </summary>
    /// <param name="app">The route builder to add to.</param>
    public static void MapConfigEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder group = app.MapGroup("/configs").RequireAdministrator();

        group.MapGet("/export", (ConfigService configs, CancellationToken ct) =>
            ExportAsync(configs, null, $"HeadendSpecific_{DateTime.UtcNow:yyyyMMdd}.zip", ct));

        group.MapGet("/{id}/export", async (string id, ConfigService configs, CancellationToken ct) =>
            await configs.GetSummaryAsync(id) is null
                ? Results.NotFound()
                : await ExportAsync(configs, [id], $"HeadendSpecific_{id}.zip", ct));
    }

    private static async Task<IResult> ExportAsync
        (ConfigService configs, IReadOnlyCollection<string>? ids, string fileName, CancellationToken ct)
    {
        MemoryStream zip = new();
        await configs.ExportArchiveAsync(zip, ids, ct);
        zip.Position = 0;
        return Results.File(zip, "application/zip", fileName);
    }
}
