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

using System.Text.RegularExpressions;
using Constellation.Core.Database.Entities;

namespace Constellation.Server.Moon.Delivery;

/// <summary>
///     The locations and areas a Star's configuration refers to.
/// </summary>
public sealed partial class InterestList
{
    /// <summary>
    ///     The primary location, or <see langword="null" /> when none is configured.
    /// </summary>
    public LocationKey? Primary { get; private init; }

    /// <summary>
    ///     The distinct configured locations, with <see cref="Primary" /> first.
    /// </summary>
    public IReadOnlyList<LocationKey> Locations { get; private init; } = [];

    /// <summary>
    ///     The configured county and zone codes, compared without case.
    /// </summary>
    public IReadOnlySet<string> Areas { get; private init; } = new HashSet<string>();

    /// <summary>
    ///     Determines whether another list has the same locations and areas.
    /// </summary>
    /// <param name="other">The list to compare with.</param>
    /// <returns>
    ///     <see langword="true" /> when the areas are equal and the locations are equal in the same order.
    /// </returns>
    public bool Matches(InterestList other) => this.Locations.SequenceEqual(other.Locations) && this.Areas.SetEquals(other.Areas);

    /// <summary>
    ///     Creates an interest list from configuration items.
    /// </summary>
    /// <param name="items">The keys and values of the configuration.</param>
    /// <returns>The interests found. Unrelated items and invalid locations are ignored.</returns>
    public static InterestList FromConfig(IEnumerable<(string Key, string Value)> items)
    {
        LocationKey? primary = null;
        List<LocationKey> locations = [];
        HashSet<LocationKey> seen = [];
        HashSet<string> areas = new(StringComparer.OrdinalIgnoreCase);
        foreach ((string key, string value) in items)
        {
            if (key is "primaryCounty" or "secondaryCounties" or "primaryZone" or "secondaryZones")
                areas.UnionWith(value.Split(',',
                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            if (!LocationItemRegex().IsMatch(key) || !LocationKey.TryParse(value, out LocationKey location)) continue;

            if (seen.Add(location)) locations.Add(location);
            if (key != "PrimaryLocation") continue;

            primary = location;
            locations.Remove(location);
            locations.Insert(0, location);
        }

        return new InterestList
        {
            Primary   = primary,
            Locations = locations,
            Areas     = areas,
        };
    }

    [GeneratedRegex(
        @"^(PrimaryLocation|BeachLocation|((Nearby|SummerGetaway|WinterGetaway)Location|(Map|MetroMap|RegionalMap|LocalRadar|Travel)City|Airport|TideStation)\d+)(_\d+)?$",
        RegexOptions.CultureInvariant)]
    private static partial Regex LocationItemRegex();
}
