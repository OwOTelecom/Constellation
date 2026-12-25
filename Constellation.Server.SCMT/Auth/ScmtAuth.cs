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
using Constellation.Server.SCMT.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;

namespace Constellation.Server.SCMT.Auth;

/// <summary>
///     Configures cookie authentication and authorization for SCMT.
/// </summary>
public static class ScmtAuth
{
    /// <summary>
    ///     The role name of administrators.
    /// </summary>
    public const string Administrator = nameof(UserRole.Administrator);

    private const string StampClaim = "scmt:stamp";

    /// <summary>
    ///     Adds cookie authentication, authorization and login revalidation.
    /// </summary>
    /// <param name="services">The services to add to.</param>
    public static void AddScmtAuthentication(this IServiceCollection services)
    {
        services
            .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name       = "Constellation.SCMT";
                options.LoginPath         = "/login";
                options.AccessDeniedPath  = "/access-denied";
                options.ExpireTimeSpan    = TimeSpan.FromHours(12);
                options.SlidingExpiration = true;
                options.Events.OnValidatePrincipal = async context =>
                {
                    if (await context.HttpContext.RequestServices.GetRequiredService<UserService>()
                            .IsCurrentAsync(context.Principal!)) return;

                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync();
                };
            });

        services
            .AddAuthorization()
            .AddCascadingAuthenticationState()
            .AddScoped<AuthenticationStateProvider, RevalidatingAuthStateProvider>();
    }

    /// <summary>
    ///     Creates the principal that represents a signed-in user.
    /// </summary>
    /// <param name="user">The user to represent.</param>
    /// <returns>A principal with the user's ID, name, role and security stamp.</returns>
    public static ClaimsPrincipal CreatePrincipal(User user) => new(new ClaimsIdentity(
    [
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Name, user.Username),
        new Claim(ClaimTypes.Role, user.Role.ToString()),
        new Claim(StampClaim, user.SecurityStamp),
    ], CookieAuthenticationDefaults.AuthenticationScheme));

    /// <summary>
    ///     Gets the user ID of a principal.
    /// </summary>
    /// <param name="principal">The principal to read.</param>
    /// <returns>The ID, or <see langword="null" /> when it is missing or invalid.</returns>
    public static Guid? GetUserId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out Guid id)
            ? id
            : null;

    /// <summary>
    ///     Maps the logout endpoint, which requires a valid antiforgery token.
    /// </summary>
    /// <param name="app">The route builder to add to.</param>
    public static void MapScmtAuthEndpoints(this IEndpointRouteBuilder app) => app.MapPost("/logout", async
        (HttpContext context, IAntiforgery antiforgery) =>
    {
        if (!await antiforgery.IsRequestValidAsync(context)) return Results.BadRequest();

        await context.SignOutAsync();
        return Results.LocalRedirect("~/login");
    });

    /// <summary>
    ///     Restricts endpoints to administrators.
    /// </summary>
    /// <typeparam name="TBuilder">The endpoint convention builder type.</typeparam>
    /// <param name="builder">The endpoints to restrict.</param>
    /// <returns>The same builder for chaining.</returns>
    public static TBuilder RequireAdministrator<TBuilder>
        (this TBuilder builder) where TBuilder : IEndpointConventionBuilder => builder.RequireAuthorization(new AuthorizeAttribute
    {
        Roles = Administrator,
    });

    /// <summary>
    ///     Gets a return URL that is safe to redirect to.
    /// </summary>
    /// <param name="url">The requested URL.</param>
    /// <returns>The URL when it is a local path, otherwise <c>/</c>.</returns>
    public static string SafeReturnUrl(string? url) => url is ['/', not '/' and not '\\', ..] or "/"
        ? url
        : "/";

    /// <param name="users">The service that stores the users.</param>
    extension(UserService users)
    {
        /// <summary>
        ///     Gets the signed-in user when the account is usable.
        /// </summary>
        /// <param name="principal">The principal to look up.</param>
        /// <returns>
        ///     The user, or <see langword="null" /> when it is missing, disabled or must change its password.
        /// </returns>
        public async Task<User?> GetUserAsync(ClaimsPrincipal principal) =>
            principal.GetUserId() is { } id && await users.GetUserAsync(id) is { Disabled: false, MustChangePassword: false } user
                ? user
                : null;

        private async Task<bool> IsCurrentAsync(ClaimsPrincipal principal) =>
            await users.GetUserAsync(principal) is { } user && user.SecurityStamp == principal.FindFirstValue(StampClaim);
    }

    private sealed class RevalidatingAuthStateProvider
        (ILoggerFactory loggerFactory, UserService users) : RevalidatingServerAuthenticationStateProvider(loggerFactory)
    {
        protected override TimeSpan RevalidationInterval => TimeSpan.FromMinutes(1);

        protected override Task<bool> ValidateAuthenticationStateAsync
            (AuthenticationState state, CancellationToken cancellationToken) => users.IsCurrentAsync(state.User);
    }
}
