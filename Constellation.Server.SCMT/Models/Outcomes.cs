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

namespace Constellation.Server.SCMT.Models;

/// <summary>
///     The outcomes of a config change for a Star.
/// </summary>
public enum ConfigDelivery
{
    /// <summary>
    ///     Nothing changed, so nothing was delivered.
    /// </summary>
    Unchanged,
    /// <summary>
    ///     The config was delivered to the connected Star.
    /// </summary>
    Delivered,
    /// <summary>
    ///     The config will be delivered when the Star connects.
    /// </summary>
    Queued,
}

/// <summary>
///     The outcome of a command or delivery to a Star.
/// </summary>
/// <param name="Success">Whether it succeeded.</param>
/// <param name="Output">The standard output, or <see langword="null" /> when there is none.</param>
/// <param name="Error">The error text, or <see langword="null" /> when there is none.</param>
public sealed record ExecOutcome(bool Success, string? Output = null, string? Error = null);
