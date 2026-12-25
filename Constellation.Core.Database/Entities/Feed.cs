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
///     Kinds of files uploaded for a feed.
/// </summary>
public enum FeedAssetKind
{
    /// <summary>
    ///     An overlay image.
    /// </summary>
    Overlay,
    /// <summary>
    ///     The reference frame used for cue detection.
    /// </summary>
    CueReference,
}

/// <summary>
///     A video feed that the Video server streams to Stars.
/// </summary>
public sealed class Feed
{
    /// <summary>
    ///     Maximum length of <see cref="Status" /> in characters.
    /// </summary>
    public const int MaxStatusLength = 512;

    /// <summary>
    ///     Unique identifier of the feed.
    /// </summary>
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>
    ///     Display name of the feed.
    /// </summary>
    [Required]
    [StringLength(64)]
    public string Name { get; set; } = "";

    /// <summary>
    ///     Whether the Video server runs the feed.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    ///     Feed settings as JSON.
    /// </summary>
    public string Settings { get; set; } = "{}";

    /// <summary>
    ///     When the settings last changed. A new value restarts the pipeline.
    /// </summary>
    public DateTimeOffset Updated { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    ///     When the workflows, variables or overlays last changed. A new value reloads them.
    /// </summary>
    public DateTimeOffset AutomationUpdated { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    ///     When a restart was last requested, or <see langword="null" /> if never.
    /// </summary>
    public DateTimeOffset? RestartRequested { get; set; }

    /// <summary>
    ///     Whether the Video server reports the feed as running.
    /// </summary>
    public bool Running { get; init; }

    /// <summary>
    ///     Status text reported by the Video server.
    /// </summary>
    [StringLength(MaxStatusLength)]
    public string? Status { get; init; }

    /// <summary>
    ///     When the Video server last reported status, or <see langword="null" /> if never.
    /// </summary>
    public DateTimeOffset? StatusUpdated { get; init; }

    /// <summary>
    ///     When a cue was last detected, or <see langword="null" /> if never.
    /// </summary>
    public DateTimeOffset? LastCue { get; init; }

    /// <summary>
    ///     Identifiers of the Stars currently receiving the feed.
    /// </summary>
    public Guid[] ConnectedStarIds { get; init; } = [];

    /// <summary>
    ///     Runtime state as JSON. See <see cref="FeedState" />.
    /// </summary>
    public string State { get; init; } = "{}";

    /// <summary>
    ///     Workflows that automate the feed.
    /// </summary>
    public List<FeedWorkflow> Workflows { get; set; } = [];

    /// <summary>
    ///     Variables of the feed and their default values.
    /// </summary>
    public List<FeedVariable> Variables { get; set; } = [];

    /// <summary>
    ///     Files uploaded for the feed.
    /// </summary>
    public List<FeedAsset> Assets { get; set; } = [];
}

/// <summary>
///     A file uploaded for a <see cref="Feed" />.
/// </summary>
public sealed class FeedAsset
{
    /// <summary>
    ///     Identifier of the feed that owns the asset.
    /// </summary>
    public Guid FeedId { get; init; }

    /// <summary>
    ///     What the file is used for.
    /// </summary>
    public FeedAssetKind Kind { get; init; }

    /// <summary>
    ///     File name, unique per feed and kind.
    /// </summary>
    [Required]
    [StringLength(255)]
    public string FileName { get; init; } = "";

    /// <summary>
    ///     Raw file content.
    /// </summary>
    public byte[] Content { get; init; } = [];
}

/// <summary>
///     A variable that commands of a <see cref="Feed" /> can reference by name.
/// </summary>
public sealed class FeedVariable
{
    /// <summary>
    ///     Maximum length of a variable name in characters.
    /// </summary>
    public const int MaxNameLength = 32;
    /// <summary>
    ///     Maximum length of a variable value in characters.
    /// </summary>
    public const int MaxValueLength = 512;

    /// <summary>
    ///     Identifier of the feed that owns the variable.
    /// </summary>
    public Guid FeedId { get; init; }

    /// <summary>
    ///     Name of the variable, unique per feed.
    /// </summary>
    [Required]
    [StringLength(MaxNameLength)]
    public string Name { get; init; } = "";

    /// <summary>
    ///     Default value, used when no workflow has set another.
    /// </summary>
    [StringLength(MaxValueLength)]
    public string Value { get; set; } = "";

    /// <summary>
    ///     Checks the name and value for problems.
    /// </summary>
    /// <returns>The error message, or <see langword="null" /> when the variable is valid.</returns>
    public string? Error() => !FeedState.IsVariableName(this.Name)
        ? $"'{this.Name}' isn't a valid variable name, use letters, digits and underscores, starting with a letter."
        : this.Name.Equals(FeedState.PresentationId, StringComparison.OrdinalIgnoreCase)
            ? $"{FeedState.PresentationId} is reserved."
            : FeedState.ValueError(this.Value);
}
