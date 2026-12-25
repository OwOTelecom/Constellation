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

using Constellation.Server.SCMT.Archives;
using Constellation.Server.SCMT.Auth;
using Constellation.Server.SCMT.Models;
using Constellation.Server.SCMT.Services;

namespace Constellation.Server.SCMT.Endpoints;

/// <summary>
///     The endpoints that serve StarBundle drafts and their files.
/// </summary>
public static class BundleEndpoints
{
    /// <summary>
    ///     Determines whether a file can be previewed as an image.
    /// </summary>
    /// <param name="file">The file to inspect.</param>
    /// <returns><see langword="true" /> for image and Viz files that are not deletions.</returns>
    public static bool HasPreview(BundleFile file) =>
        !file.IsDelete && (FeedService.ImageContentType(file.Name) is not null || VizImage.IsVizFile(file.Name));

    /// <summary>
    ///     Maps the administrator endpoints for exporting, downloading and previewing.
    /// </summary>
    /// <param name="app">The route builder to add to.</param>
    public static void MapBundleEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder group = app.MapGroup("/bundles/{id:guid}").RequireAdministrator();

        group.MapGet("/export", async (Guid id, BundleService bundles, CancellationToken ct) =>
        {
            if (await bundles.GetBundleAsync(id) is null) return Results.NotFound();

            (string fileName, string path) = await bundles.BuildAsync(id, ct);
            return Results.File(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None, 81920,
                FileOptions.DeleteOnClose | FileOptions.Asynchronous), "application/zip", fileName);
        });

        group.MapGet("/file", async (Guid id, string path, BundleService bundles) =>
            await bundles.OpenFileAsync(id, path) is var (file, content)
                ? Results.File(content, "application/octet-stream", file.Name)
                : Results.NotFound());

        group.MapGet("/preview", async (Guid id, string path, BundleService bundles) =>
        {
            if (await bundles.OpenFileAsync(id, path) is not var (file, content)) return Results.NotFound();
            if (FeedService.ImageContentType(file.Name) is { } contentType) return Results.File(content, contentType);

            await using (content)
            {
                if (!VizImage.IsVizFile(file.Name) || file.Size > 64 * 1024 * 1024) return Results.NotFound();

                using MemoryStream buffer = new((int)file.Size);
                await content.CopyToAsync(buffer);
                return VizImage.Preview(file.Name, buffer.GetBuffer().AsSpan(0, (int)buffer.Length)) is { } png
                    ? Results.File(png, "image/png")
                    : Results.NotFound();
            }
        });
    }
}
