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
///     Config assignments of a <see cref="Star" />.
/// </summary>
public sealed record StarSettings
{
    /// <summary>
    ///     Validation message for an invalid config ID.
    /// </summary>
    public const string ConfigIdError = "Config ID must be 6 digits.";
    /// <summary>
    ///     Regular expression for a six-digit config ID.
    /// </summary>
    public const string ConfigIdPattern = @"^[0-9]{6}\z";

    /// <summary>
    ///     Identifier of the assigned headend config.
    /// </summary>
    [Required]
    [RegularExpression(ConfigIdPattern, ErrorMessage = ConfigIdError)]
    public string ConfigId { get; set; } = "";

    /// <summary>
    ///     Identifier of the config that supplies crawls, or <see langword="null" /> for none.
    /// </summary>
    public string? CrawlConfigId { get; set; }
}
