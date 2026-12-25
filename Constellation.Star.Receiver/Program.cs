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

using Constellation.Core.Shared.Configuration;
using Constellation.Star.Receiver.Services;
using Microsoft.Extensions.Options;
using Serilog;

namespace Constellation.Star.Receiver;

/// <summary>
///     Hosts the receiver as a console application or Windows service.
/// </summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        if (OperatingSystem.IsWindows() && ServiceInstaller.TryRun(args, out int code)) return code;

        HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
        Log.Logger = new LoggerConfiguration().ReadFrom.Configuration(builder.Configuration).CreateLogger();
        builder.Services.AddSerilog(dispose: true);
        builder.Services.AddWindowsService();

        builder.Services
            .AddOptions<ReceiverOptions>()
            .BindConfiguration("Receiver")
            .ValidateOnStart();
        builder.Services.AddSingleton<IOptionsMonitor<ReceiverOptions>, LastValidOptionsMonitor<ReceiverOptions>>();
        builder.Services.AddSingleton<IValidateOptions<ReceiverOptions>, ReceiverOptionsValidator>();

        builder.Services.AddSingleton<ExecRunner>();
        builder.Services.AddHostedService<VideoReceiverService>();
        builder.Services.AddHostedService<ScmtReceiverService>();

        builder.Build().Run();

        return 0;
    }
}
