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
///     Represents the outcome of a <see cref="TransferRequest" />.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class TransferResult
{
    /// <summary>
    ///     The identifier of the transfer.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    ///     Whether the complete file was stored.
    /// </summary>
    public bool Success { get; init; }

    /// <summary>
    ///     The full path of the stored file, or <see langword="null" /> when the transfer failed.
    /// </summary>
    public string? Path { get; init; }

    /// <summary>
    ///     The number of bytes stored, or 0 when the transfer failed.
    /// </summary>
    public long Bytes { get; init; }

    /// <summary>
    ///     The reason for the failure, or <see langword="null" /> when the transfer succeeded.
    /// </summary>
    public string? Error { get; init; }
}
