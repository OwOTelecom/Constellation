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

using Constellation.Core.Database.Entities;
using Constellation.Server.SCMT.Auth;
using Constellation.Server.SCMT.Services;

namespace Constellation.Server.SCMT.Endpoints;

/// <summary>
///     The endpoints that serve feed images.
/// </summary>
public static class FeedEndpoints
{
    /// <summary>
    ///     Maps the administrator endpoints for overlay and cue reference images.
    /// </summary>
    /// <param name="app">The route builder to add to.</param>
    public static void MapFeedEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder feeds = app.MapGroup("/feeds/{id:guid}").RequireAdministrator();
        feeds.MapGet("/overlays/{name}", (Guid id, string name, FeedService service) =>
            ImageAsync(service.GetAssetAsync(id, FeedAssetKind.Overlay, name)));
        feeds.MapGet("/cue-reference", (Guid id, FeedService service) =>
            ImageAsync(service.GetAssetAsync(id, FeedAssetKind.CueReference, null)));
    }

    private static async Task<IResult> ImageAsync
        (Task<(string FileName, byte[] Content)?> asset) => await asset is var (fileName, content)
        ? Results.File(content, FeedService.ImageContentType(fileName) ?? "image/png")
        : Results.NotFound();
}
