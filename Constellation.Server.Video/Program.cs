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
using Constellation.Server.Video.Feeds;
using Constellation.Server.Video.Hubs;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace Constellation.Server.Video;

/// <summary>
///     The entry point of the Video server.
/// </summary>
public static class Program
{
    /// <summary>
    ///     Configures and runs the Video server.
    /// </summary>
    /// <param name="args">The command line arguments.</param>
    /// <exception cref="InvalidOperationException">The database connection string is not configured.</exception>
    public static void Main(string[] args)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
        Log.Logger = new LoggerConfiguration().ReadFrom.Configuration(builder.Configuration).CreateLogger();
        builder.Services.AddSerilog(dispose: true);
        builder.Services.AddHostedService<DiscordWebhookService>();

        string connectionString = builder.Configuration.GetConnectionString("Default") ??
                                  throw new InvalidOperationException("ConnectionStrings:Default is not configured.");

        builder.Services.AddDbContextFactory<DatabaseContext>(options => options.UseNpgsql(connectionString));
        builder.Services.AddSingleton<StarConnections>();
        builder.Services.AddSingleton<FeedManager>();
        builder.Services.AddHostedService<DatabaseWatcher>();

        builder.Services
            .AddSignalR(hub => hub.MaximumReceiveMessageSize = 1024 * 1024)
            .AddMessagePackProtocol();

        WebApplication app = builder.Build();

        app.UseWhen(context => context.Request.Path.StartsWithSegments(VideoHubMethods.Path),
            hub => hub.UseMiddleware<HubAuthMiddleware>());
        app.MapHub<VideoHub>(VideoHubMethods.Path);

        app.Run();
    }
}
