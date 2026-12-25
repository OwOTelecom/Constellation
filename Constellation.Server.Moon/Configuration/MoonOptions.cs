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
using JetBrains.Annotations;

namespace Constellation.Server.Moon.Configuration;

/// <summary>
///     The configuration of Moon weather data delivery.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class MoonOptions : IValidatableObject
{
    /// <summary>
    ///     Whether weather data is collected and delivered.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    ///     The weather API key. Required when <see cref="Enabled" /> is set.
    /// </summary>
    public string ApiKey { get; set; } = "";

    /// <summary>
    ///     The base URL of the weather API.
    /// </summary>
    [Required]
    [Url]
    public string ApiUrl { get; set; } = "https://api.weather.com/";

    /// <summary>
    ///     The language requested from the weather API.
    /// </summary>
    [Required]
    public string Language { get; set; } = "en-US";

    /// <summary>
    ///     The unit system code requested from the weather API.
    /// </summary>
    [Required]
    public string Units { get; set; } = "e";

    /// <summary>
    ///     The maximum number of parallel requests when an endpoint is queried for many locations.
    /// </summary>
    [Range(1, 32)]
    public int MaxConcurrentRequests { get; set; } = 4;

    /// <summary>
    ///     The location import settings.
    /// </summary>
    [Required]
    public LocationOptions Locations { get; set; } = new();

    /// <summary>
    ///     The national location settings.
    /// </summary>
    [Required]
    public NationalOptions National { get; set; } = new();

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (this.Enabled && string.IsNullOrWhiteSpace(this.ApiKey))
            yield return new ValidationResult($"{nameof(this.ApiKey)} is required when Moon is enabled.",
                [nameof(this.ApiKey)]);
        if (this is { Enabled: true, National: { Enabled: true, Path: not { Length: > 0 } } })
            yield return new ValidationResult("National:Path is required when National is enabled.",
                [nameof(this.National)]);
    }
}

/// <summary>
///     The settings for importing locations.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class LocationOptions
{
    /// <summary>
    ///     The SQLite location database, relative to the content root. Without it, nothing is imported.
    /// </summary>
    public string? Path { get; set; }
}

/// <summary>
///     The settings for national locations.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class NationalOptions
{
    /// <summary>
    ///     Whether data for national locations is delivered too.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    ///     The XML list of national locations, relative to the content root.
    /// </summary>
    public string? Path { get; set; }
}
