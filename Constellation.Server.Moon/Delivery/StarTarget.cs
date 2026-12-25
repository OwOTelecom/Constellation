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

namespace Constellation.Server.Moon.Delivery;

/// <summary>
///     A Star that should receive data.
/// </summary>
/// <param name="Id">The ID of the Star.</param>
/// <param name="Interests">The locations and areas the Star needs data for.</param>
public sealed record StarTarget(Guid Id, InterestList Interests);
