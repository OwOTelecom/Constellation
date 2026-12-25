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
///     Represents a signed command for a Star to run.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class ExecRequest
{
    /// <summary>
    ///     Whether <c>-async</c> is passed to the executable.
    /// </summary>
    public bool Async { get; init; }

    /// <summary>
    ///     The command text, which may contain <c>{StartTime}</c> and <c>{Now}</c> tokens.
    /// </summary>
    public string Command { get; init; } = "";

    /// <summary>
    ///     The signing time in Unix milliseconds.
    /// </summary>
    public long Timestamp { get; init; }

    /// <summary>
    ///     The cue point in 90 kHz ticks, or <see langword="null" /> to run immediately.
    /// </summary>
    public long? Pts { get; init; }

    /// <summary>
    ///     The random value that prevents the request from being replayed.
    /// </summary>
    public string Nonce { get; init; } = "";

    /// <summary>
    ///     The hexadecimal HMAC-SHA256 signature of the other values.
    /// </summary>
    public string Signature { get; init; } = "";
}
