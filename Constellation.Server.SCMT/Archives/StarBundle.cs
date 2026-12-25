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
using System.Security.Cryptography;
using System.Text;

namespace Constellation.Server.SCMT.Archives;

/// <summary>
///     Builds StarBundle archives from text files.
/// </summary>
public static class StarBundle
{
    /// <summary>
    ///     Builds a managed StarBundle that adds the given files.
    /// </summary>
    /// <param name="files">The Star destination paths and their text.</param>
    /// <param name="now">The time used for the bundle version and apply date.</param>
    /// <returns>The file name, taken from the version, and the ZIP content.</returns>
    public static (string FileName, byte[] Content) Build
        (IReadOnlyList<(string Destination, string Text)> files, DateTimeOffset now)
    {
        long version = VersionAt(now);
        StarBundleManifest manifest = new()
        {
            Version   = version,
            ApplyDate = DateOnly.FromDateTime(now.UtcDateTime),
            Type      = StarBundleType.Managed,
        };

        using MemoryStream buffer = new();
        using (ZipArchive zip = new(buffer, ZipArchiveMode.Create, true))
        {
            HashSet<string> sources = [];
            foreach ((string destination, string text) in files)
            {
                byte[] content = Encoding.UTF8.GetBytes(text);
                string source =
                    $"{Path.GetFileNameWithoutExtension(destination.Replace('\\', '/'))}_{Convert.ToHexStringLower(MD5.HashData(content))}";
                if (sources.Add(source)) Write(zip, source, content);
                manifest.Actions.Add(new StarBundleAction(StarBundleActionKind.Add, destination, source, version, null));
            }

            HeadendArchive.WriteEntry(zip, StarBundleManifest.EntryName, manifest.Write());
        }

        return ($"{version}.zip", buffer.ToArray());
    }

    /// <summary>
    ///     Gets the bundle version for a time.
    /// </summary>
    /// <param name="time">The time to convert.</param>
    /// <returns>The UTC ticks, rounded down to the millisecond.</returns>
    public static long VersionAt(DateTimeOffset time) => time.UtcTicks - time.UtcTicks % TimeSpan.TicksPerMillisecond;

    private static void Write(ZipArchive zip, string name, byte[] content)
    {
        using Stream entry = zip.CreateEntry(name).Open();
        entry.Write(content);
    }
}
