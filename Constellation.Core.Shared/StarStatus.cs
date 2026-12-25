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

using JetBrains.Annotations;

namespace Constellation.Core.Shared;

/// <summary>
///     Represents a status report from a Star.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class StarStatus
{
    /// <summary>
    ///     The state of each monitored process.
    /// </summary>
    public IReadOnlyList<ProcessStatus> Processes { get; init; } = [];
}

/// <summary>
///     Represents the state of a monitored process.
/// </summary>
/// <param name="Name">The process name.</param>
/// <param name="Uptime">
///     The time since the oldest instance started, or <see langword="null" /> when none is running. It is zero when the
///     start time cannot be read.
/// </param>
public sealed record ProcessStatus(string Name, TimeSpan? Uptime);
