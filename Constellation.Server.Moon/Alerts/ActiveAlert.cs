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

using Constellation.Core.Weather.WeatherCompany;

namespace Constellation.Server.Moon.Alerts;

/// <summary>
///     An unexpired alert with its resolved codes and style.
/// </summary>
/// <param name="Alert">The headline as returned by the API.</param>
/// <param name="Phenomena">The trimmed phenomena code, or an empty string when the alert has none.</param>
/// <param name="Significance">The significance code that matched <paramref name="Style" />.</param>
/// <param name="Style">The priority and presentation of the alert.</param>
/// <param name="Expiration">The earlier of the alert's expire and end times.</param>
public sealed record ActiveAlert
    (AlertHeadline Alert, string Phenomena, string Significance, AlertStyle Style, DateTimeOffset Expiration);
