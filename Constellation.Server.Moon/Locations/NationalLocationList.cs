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

using System.Xml;
using System.Xml.Linq;
using Constellation.Core.Database.Entities;
using Constellation.Server.Moon.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Constellation.Server.Moon.Locations;

/// <summary>
///     The configured list of national locations.
/// </summary>
/// <param name="options">The configured options.</param>
/// <param name="environment">Provides the content root for relative paths.</param>
public sealed class NationalLocationList(IOptions<MoonOptions> options, IHostEnvironment environment)
{
    private static readonly ILogger Log = Serilog.Log.ForContext<NationalLocationList>();

    private readonly Lazy<IReadOnlyList<LocationKey>> keys = new(() => Load(options.Value.National, environment.ContentRootPath));

    /// <summary>
    ///     The keys of the national locations. Empty when disabled or unreadable.
    /// </summary>
    /// <remarks>The list is loaded once, on first use.</remarks>
    public IReadOnlyList<LocationKey> Keys => this.keys.Value;

    private static List<LocationKey> Load(NationalOptions national, string root)
    {
        if (national is not { Enabled: true, Path: { Length: > 0 } configured }) return [];

        string path = Path.Combine(root, configured);
        try
        {
            List<LocationKey> keys = [];
            foreach (XElement text in XDocument.Load(path).Descendants("Text"))
                if (LocationKey.TryParse(text.Value.Split(';')[0], out LocationKey key))
                    keys.Add(key);

            Log.Information("Loaded {Locations} national locations from {Path}", keys.Count, path);
            return keys;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or XmlException)
        {
            Log.Error(exception, "Could not read the national location list {Path}, delivering no national data", path);
            return [];
        }
    }
}
