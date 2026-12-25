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
///     Represents a signed request for a Star to download a file.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class TransferRequest
{
    /// <summary>
    ///     The transfer identifier, which forms part of the download URL.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    ///     The name to store the file under, without a directory.
    /// </summary>
    public string FileName { get; init; } = "";

    /// <summary>
    ///     The exact file size in bytes.
    /// </summary>
    public long Size { get; init; }

    /// <summary>
    ///     The signing time in Unix milliseconds.
    /// </summary>
    public long Timestamp { get; init; }

    /// <summary>
    ///     The random value included in the signature.
    /// </summary>
    public string Nonce { get; init; } = "";

    /// <summary>
    ///     The hexadecimal HMAC-SHA256 signature of the other values.
    /// </summary>
    public string Signature { get; init; } = "";
}
