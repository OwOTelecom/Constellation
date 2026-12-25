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

using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Nodes;
using Constellation.Core.Database.Entities;
using Constellation.Core.Shared;
using Constellation.Core.Shared.Configuration;
using Constellation.Server.SCMT.Auth;
using Constellation.Server.SCMT.Configuration;
using Constellation.Server.SCMT.Services;
using Microsoft.Extensions.Options;

namespace Constellation.Server.SCMT.Endpoints;

/// <summary>
///     The endpoint that serves preconfigured receiver packages.
/// </summary>
public static class ReceiverPackageEndpoints
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
    };

    /// <summary>
    ///     Maps the administrator endpoint that downloads an I2 Star's receiver.
    /// </summary>
    /// <param name="app">The route builder to add to.</param>
    public static void MapReceiverPackageEndpoints(this IEndpointRouteBuilder app) => app
        .MapGet("/stars/{id:guid}/receiver", async
        (
            Guid id,
            HttpRequest request,
            StarService stars,
            IOptionsSnapshot<ReceiverPackageOptions> options,
            IHostEnvironment environment
        ) =>
        {
            if (await stars.GetStarAsync(id) is not { Model: StarModel.I2 } star) return Results.NotFound();

            string binaries = Path.Combine(environment.ContentRootPath, options.Value.Path);
            string example = Path.Combine(binaries, "appsettings.example.json");
            return File.Exists(example)
                ? Results.File(Build(binaries, Settings(star, options.Value, request, example)), "application/zip",
                    $"Constellation.Star.Receiver.{string.Concat(star.Name.Where(char.IsAsciiLetterOrDigit))}.zip")
                : Results.Problem("The receiver binaries are not available on this server.",
                    statusCode: StatusCodes.Status503ServiceUnavailable);
        })
        .RequireAdministrator();

    private static FileStream Build(string binaries, object settings)
    {
        FileStream package = new(Path.GetTempFileName(), FileMode.Create, FileAccess.ReadWrite, FileShare.None, 81920,
            FileOptions.DeleteOnClose | FileOptions.Asynchronous);
        try
        {
            using (ZipArchive zip = new(package, ZipArchiveMode.Create, true))
            {
                foreach (string file in Directory.EnumerateFiles(binaries, "*", SearchOption.AllDirectories))
                {
                    string name = Path.GetRelativePath(binaries, file).Replace('\\', '/');
                    if (!name.StartsWith("appsettings.", StringComparison.OrdinalIgnoreCase) &&
                        !name.EndsWith(".pdb", StringComparison.OrdinalIgnoreCase))
                        zip.CreateEntryFromFile(file, name, CompressionLevel.Fastest);
                }

                using Stream entry = zip.CreateEntry("appsettings.json").Open();
                JsonSerializer.Serialize(entry, settings, Json);
            }

            package.Position = 0;
            return package;
        }
        catch
        {
            package.Dispose();
            throw;
        }
    }

    private static object Settings(Star star, ReceiverPackageOptions options, HttpRequest request, string example)
    {
        string baseUrl = (string.IsNullOrWhiteSpace(options.PublicUrl)
            ? $"{request.Scheme}://{request.Host}{request.PathBase}"
            : options.PublicUrl).TrimEnd('/');
        ReceiverOptions receiver = new()
        {
            StarId = star.Id,
            Key    = star.Key,
            Video =
            {
                Enabled = !string.IsNullOrWhiteSpace(options.VideoHubUrl),
            },
            Scmt =
            {
                Enabled   = true,
                HubUrl    = baseUrl + StarHubMethods.Path,
                Processes = ScmtOptions.DefaultProcesses,
            },
        };
        if (receiver.Video.Enabled) receiver.Video.HubUrl = options.VideoHubUrl!;

        return new
        {
            Serilog  = JsonNode.Parse(File.ReadAllText(example))?["Serilog"],
            Receiver = receiver,
        };
    }
}
