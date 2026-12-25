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

using System.ComponentModel.DataAnnotations;

namespace Constellation.Core.Database.Entities;

/// <summary>
///     A stored headend config.
/// </summary>
public sealed class HeadendConfig
{
    /// <summary>
    ///     Six-digit config ID.
    /// </summary>
    [StringLength(6)]
    public string Id { get; init; } = "";

    /// <summary>
    ///     When the config was last updated.
    /// </summary>
    public DateTimeOffset Updated { get; init; }

    /// <summary>
    ///     Files that make up the config.
    /// </summary>
    public List<HeadendConfigFile> Files { get; init; } = [];
}

/// <summary>
///     A single file of a <see cref="HeadendConfig" />.
/// </summary>
public sealed class HeadendConfigFile
{
    /// <summary>
    ///     Identifier of the config that owns the file.
    /// </summary>
    public string ConfigId { get; init; } = "";

    /// <summary>
    ///     Path of the file within a headend archive.
    /// </summary>
    public string Path { get; init; } = "";

    /// <summary>
    ///     Text content of the file.
    /// </summary>
    public string Content { get; init; } = "";
}
