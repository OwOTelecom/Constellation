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
///     An alert event with every area it affects.
/// </summary>
/// <param name="Alert">The most recently processed headline of the event.</param>
/// <param name="Key">The codes that identify the event.</param>
/// <param name="Expiration">The earlier of the alert's expire and end times.</param>
/// <param name="Cancelled">Whether the event is cancelled in all of its areas.</param>
/// <param name="Areas">The headlines of the event, one for each area.</param>
public sealed record AlertEvent
(
    AlertHeadline Alert,
    AlertEventKey Key,
    DateTimeOffset Expiration,
    bool Cancelled,
    IReadOnlyList<AlertHeadline> Areas
);

/// <summary>
///     The codes by which a Star identifies an alert event.
/// </summary>
/// <param name="Office">The code of the issuing office.</param>
/// <param name="Phenomena">The phenomena code.</param>
/// <param name="Significance">The significance code.</param>
/// <param name="TrackingNumber">The numeric event tracking number, <c>0000</c> for untracked events.</param>
public sealed record AlertEventKey(string Office, string Phenomena, string Significance, string TrackingNumber);
