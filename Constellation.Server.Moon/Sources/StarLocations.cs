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

using Constellation.Core.Database.Entities;

namespace Constellation.Server.Moon.Sources;

/// <summary>
///     The resolved locations a Star needs data for.
/// </summary>
/// <param name="All">All configured locations of the Star.</param>
public sealed record StarLocations(IReadOnlyList<Location> All)
{
    /// <summary>
    ///     The locations in <see cref="All" /> with location type <c>1</c>.
    /// </summary>
    public IReadOnlyList<Location> Cities { get; } = [.. All.Where(location => location.LocType == "1")];

    /// <summary>
    ///     The configured county and zone codes.
    /// </summary>
    public IReadOnlySet<string> Areas { get; init; } = new HashSet<string>();

    /// <summary>
    ///     The primary city and the cities within the configured counties and zones.
    /// </summary>
    public IReadOnlyList<Location> Local { get; init; } = [];

    /// <summary>
    ///     The national locations.
    /// </summary>
    public IReadOnlyList<Location> National { get; init; } = [];
}
