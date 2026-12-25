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

using Constellation.Server.SCMT.Archives;

namespace Constellation.Server.SCMT.Models;

/// <summary>
///     A snapshot of a StarBundle draft.
/// </summary>
public sealed class BundleDraft
{
    /// <summary>
    ///     The display name of the draft.
    /// </summary>
    public string Name { get; init; } = "";

    /// <summary>
    ///     The bundle type.
    /// </summary>
    public StarBundleType Type { get; init; }

    /// <summary>
    ///     The date on which the bundle applies.
    /// </summary>
    public DateOnly ApplyDate { get; init; }

    /// <summary>
    ///     The default StarFlags for newly added files, or <see langword="null" /> for none.
    /// </summary>
    public string? StarFlags { get; init; }

    /// <summary>
    ///     The file actions in the draft.
    /// </summary>
    public IReadOnlyList<BundleFile> Files { get; init; } = [];
}

/// <summary>
///     A file action in a draft with its stored size.
/// </summary>
/// <param name="Action">The manifest action.</param>
/// <param name="Size">The content size in bytes, or zero for a deletion.</param>
public sealed record BundleFile(StarBundleAction Action, long Size)
{
    /// <summary>
    ///     The file path on the Star.
    /// </summary>
    public string Destination => this.Action.Destination;

    /// <summary>
    ///     Whether the action deletes the file.
    /// </summary>
    public bool IsDelete => this.Action.Kind == StarBundleActionKind.Delete;

    /// <summary>
    ///     The file name without its folders.
    /// </summary>
    public string Name => this.Destination[(this.Destination.LastIndexOf('\\') + 1)..];
}

/// <summary>
///     An overview of a StarBundle draft.
/// </summary>
/// <param name="Id">The draft ID.</param>
/// <param name="Name">The display name.</param>
/// <param name="Type">The bundle type.</param>
/// <param name="Files">The number of file actions, including deletions.</param>
/// <param name="Size">The total size of the distinct stored files, in bytes.</param>
/// <param name="Updated">When the draft was last saved.</param>
public sealed record BundleSummary
(
    Guid Id,
    string Name,
    StarBundleType Type,
    int Files,
    long Size,
    DateTimeOffset Updated
);

/// <summary>
///     A file to add to a StarBundle draft.
/// </summary>
/// <param name="Destination">The file path on the Star.</param>
/// <param name="Open">Opens the content stream, which the reader disposes.</param>
public sealed record BundleUpload(string Destination, Func<Stream> Open);

/// <summary>
///     The result of adding a ZIP to a StarBundle draft.
/// </summary>
/// <param name="Added">The number of files added.</param>
/// <param name="Skipped">The entries skipped because their paths are invalid.</param>
public sealed record BundleArchiveResult(int Added, IReadOnlyList<string> Skipped);
