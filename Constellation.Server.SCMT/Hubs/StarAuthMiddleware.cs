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

using System.Security.Claims;
using Constellation.Core.Database.Entities;
using Constellation.Core.Shared;
using Constellation.Server.SCMT.Services;

namespace Constellation.Server.SCMT.Hubs;

/// <summary>
///     Authenticates Star hub requests by their access token.
/// </summary>
/// <param name="next">The next middleware.</param>
/// <param name="stars">The service that supplies the Star keys.</param>
public sealed class StarAuthMiddleware(RequestDelegate next, StarService stars)
{
    private static readonly ILogger Log = Serilog.Log.ForContext<StarAuthMiddleware>();

    /// <summary>
    ///     Continues with the Star as the user, or responds with status 401.
    /// </summary>
    /// <param name="context">The request context.</param>
    /// <returns>A task that completes when the request is handled.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        if (await HubAuth.AuthenticateAsync(context.Request.Headers.Authorization,
                async id => await stars.GetStarAsync(id) is { Model: StarModel.I2 } star
                    ? star.Key
                    : null) is { } user)
        {
            context.User = user;
            await next(context);
            return;
        }

        Log.Warning("Rejected Star hub request from {RemoteAddress}: missing or invalid access token",
            context.Connection.RemoteIpAddress);
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
    }

    /// <summary>
    ///     Maps the Star hub and its file transfers behind this middleware.
    /// </summary>
    /// <param name="app">The application to add to.</param>
    public static void MapStarHub(WebApplication app) => app.MapWhen(
        context => context.Request.Path.StartsWithSegments(StarHubMethods.Path), star =>
        {
            star.UseMiddleware<StarAuthMiddleware>();
            star.UseRouting();
            star.UseEndpoints(endpoints =>
            {
                endpoints.MapHub<StarHub>(StarHubMethods.Path);
                endpoints.MapGet(StarHubMethods.Path + StarHubMethods.Transfers + "/{id:guid}", SendTransferAsync);
            });
        });

    /// <summary>
    ///     Gets the Star ID of an authenticated principal.
    /// </summary>
    /// <param name="principal">The principal created by this middleware.</param>
    /// <returns>The Star ID.</returns>
    public static Guid StarId(ClaimsPrincipal principal) => Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static async Task SendTransferAsync(Guid id, HttpContext context, StarLink link)
    {
        if (link.BeginTransfer(id, StarId(context.User)) is not { } transfer)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        context.Response.ContentType   = "application/octet-stream";
        context.Response.ContentLength = transfer.Size;
        try
        {
            await transfer.Pipe.Reader.CopyToAsync(context.Response.Body, context.RequestAborted);
            await transfer.Pipe.Reader.CompleteAsync();
        }
        catch (Exception exception)
        {
            await transfer.Pipe.Reader.CompleteAsync(exception);
            context.Abort();
        }
    }
}
