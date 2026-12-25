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

using Constellation.Core.Shared;

namespace Constellation.Server.Video.Hubs;

/// <summary>
///     Rejects hub requests without a valid Star access token.
/// </summary>
/// <param name="next">The next middleware.</param>
/// <param name="connections">Provides the keys of the Stars.</param>
public sealed class HubAuthMiddleware
(
    RequestDelegate next,
    StarConnections connections
)
{
    private static readonly ILogger Log = Serilog.Log.ForContext<HubAuthMiddleware>();

    /// <summary>
    ///     Authenticates a request, or responds with status 401.
    /// </summary>
    /// <param name="context">The request context.</param>
    /// <returns>A task that completes when the request was handled.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        if (await HubAuth.AuthenticateAsync(context.Request.Headers.Authorization,
                id => connections.GetKeyAsync(id, context.RequestAborted)) is { } user)
        {
            context.User = user;
            await next(context);
            return;
        }

        Log.Warning("Rejected hub request from {RemoteAddress}: missing or invalid access token",
            context.Connection.RemoteIpAddress);
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
    }
}
