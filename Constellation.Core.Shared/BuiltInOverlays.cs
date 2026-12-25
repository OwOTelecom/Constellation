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

using System.Collections.Frozen;

namespace Constellation.Core.Shared;

/// <summary>
///     Provides the overlay images embedded in this assembly.
/// </summary>
public static class BuiltInOverlays
{
    private const string Prefix = "Overlays/";

    /// <summary>
    ///     The encoded image bytes, keyed by case-insensitive file name.
    /// </summary>
    public static FrozenDictionary<string, byte[]> Images { get; } = typeof(BuiltInOverlays).Assembly.GetManifestResourceNames()
        .Where(name => name.StartsWith(Prefix, StringComparison.Ordinal))
        .ToFrozenDictionary(name => name[Prefix.Length..], Read, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    ///     The overlay file names in alphabetical order.
    /// </summary>
    public static IReadOnlyList<string> Names { get; } = [.. Images.Keys.Order(StringComparer.OrdinalIgnoreCase)];

    /// <summary>
    ///     Determines whether a built-in overlay has the given file name, ignoring case.
    /// </summary>
    /// <param name="name">The file name to look up.</param>
    /// <returns><see langword="true" /> when the overlay exists. A <see langword="null" /> name never matches.</returns>
    public static bool Contains(string? name) => name is not null && Images.ContainsKey(name);

    /// <summary>
    ///     Reads an embedded resource into memory.
    /// </summary>
    /// <param name="resource">The manifest resource name, which must exist.</param>
    /// <returns>The resource bytes.</returns>
    internal static byte[] Read(string resource)
    {
        using Stream stream = typeof(BuiltInOverlays).Assembly.GetManifestResourceStream(resource)!;
        byte[] content = new byte[stream.Length];
        stream.ReadExactly(content);
        return content;
    }
}
