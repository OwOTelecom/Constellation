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

using Constellation.Core.Database;
using Constellation.Core.Shared;
using Constellation.Server.Moon;
using Constellation.Server.Moon.Delivery;
using Constellation.Server.SCMT.Auth;
using Constellation.Server.SCMT.Components;
using Constellation.Server.SCMT.Configuration;
using Constellation.Server.SCMT.Endpoints;
using Constellation.Server.SCMT.Hubs;
using Constellation.Server.SCMT.Services;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace Constellation.Server.SCMT;

/// <summary>
///     The entry point of the SCMT server.
/// </summary>
public static class Program
{
    /// <summary>
    ///     Configures and runs the server, applying database migrations at startup.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>A task that completes when the server stops.</returns>
    public static async Task Main(string[] args)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
        Log.Logger = new LoggerConfiguration().ReadFrom.Configuration(builder.Configuration).CreateLogger();
        builder.Services.AddSerilog(dispose: true);
        builder.Services.AddHostedService<DiscordWebhookService>();

        builder.Services.AddRazorComponents()
            .AddInteractiveServerComponents()
            .AddHubOptions(hub => hub.MaximumReceiveMessageSize = 8 * 1024 * 1024);
        builder.Services.AddScmtAuthentication();
        builder.Services.AddSignalR().AddHubOptions<StarHub>(hub => hub.MaximumReceiveMessageSize = 1024 * 1024);
        builder.Services.AddDbContextFactory<DatabaseContext>(options => options.UseNpgsql(
            builder.Configuration.GetConnectionString("Default") ??
            throw new InvalidOperationException("ConnectionStrings:Default is not configured.")));

        builder.Services.AddOptions<ReceiverPackageOptions>()
            .BindConfiguration("ReceiverPackage")
            .ValidateDataAnnotations()
            .ValidateOnStart();

        builder.Services.AddSingleton<StarLink>();
        builder.Services.AddSingleton<FeedService>();
        builder.Services.AddSingleton<StarService>();
        builder.Services.AddSingleton<UserService>();
        builder.Services.AddSingleton<ConfigService>();
        builder.Services.AddSingleton<BundleService>();
        builder.Services.AddScoped<ConfirmService>();
        builder.Services.AddSingleton<IStarGateway, MoonStarGateway>();
        builder.Services.AddMoon();

        WebApplication app = builder.Build();

        await using (DatabaseContext db = await app.Services.GetRequiredService<IDbContextFactory<DatabaseContext>>()
                         .CreateDbContextAsync())
        {
            await db.Database.MigrateAsync();
        }

        if (await app.Services.GetRequiredService<UserService>().SeedAsync())
            Log.Warning(
                "No users exist, created administrator {Username} with password {Password}, change it after signing in",
                UserService.SeedUsername, UserService.SeedPassword);

        _ = app.Services.GetRequiredService<StarService>().RefreshHeadendNamesAsync();

        StarAuthMiddleware.MapStarHub(app);

        if (!app.Environment.IsDevelopment())
            app.UseExceptionHandler("/Error");

        app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseAntiforgery();

        app.MapStaticAssets();
        app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
        app.MapScmtAuthEndpoints();
        app.MapConfigEndpoints();
        app.MapBundleEndpoints();
        app.MapFeedEndpoints();
        app.MapReceiverPackageEndpoints();

        await app.RunAsync();
    }
}
