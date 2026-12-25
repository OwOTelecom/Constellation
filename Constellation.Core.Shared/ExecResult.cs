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
///     Represents the outcome of an <see cref="ExecRequest" />.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class ExecResult
{
    /// <summary>
    ///     Whether the process exited with code 0.
    /// </summary>
    public bool Success { get; init; }

    /// <summary>
    ///     The process exit code, or <see langword="null" /> when it did not run to completion.
    /// </summary>
    public int? ExitCode { get; init; }

    /// <summary>
    ///     The trimmed standard output, or <see langword="null" /> when it was not collected.
    /// </summary>
    public string? StandardOutput { get; init; }

    /// <summary>
    ///     The trimmed standard error, or <see langword="null" /> when it was not collected.
    /// </summary>
    public string? StandardError { get; init; }

    /// <summary>
    ///     The reason the command failed or its output is missing, if known.
    /// </summary>
    public string? Error { get; init; }

    /// <summary>
    ///     The command with its tokens expanded, or <see langword="null" /> when it was never run.
    /// </summary>
    public string? Command { get; set; }

    /// <summary>
    ///     Creates a failed result.
    /// </summary>
    /// <param name="error">The reason for the failure.</param>
    /// <returns>A result that contains only the error.</returns>
    public static ExecResult Failed(string error) => new()
    {
        Error = error,
    };
}
