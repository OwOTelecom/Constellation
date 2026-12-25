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

namespace Constellation.Server.SCMT.Configuration;

/// <summary>
///     The options for building receiver packages.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class ReceiverPackageOptions : IValidatableObject
{
    /// <summary>
    ///     The receiver binaries folder, relative to the content root unless absolute.
    /// </summary>
    [Required]
    public string Path { get; set; } = "receiver";

    /// <summary>
    ///     The public base URL of SCMT, or blank to use the request's URL.
    /// </summary>
    public string? PublicUrl { get; set; }

    /// <summary>
    ///     The video hub URL, or blank to disable video in the package.
    /// </summary>
    public string? VideoHubUrl { get; set; }

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach ((string name, string? url) in new[]
                 {
                     (nameof(this.PublicUrl), this.PublicUrl), (nameof(this.VideoHubUrl), this.VideoHubUrl),
                 })
            if (!string.IsNullOrWhiteSpace(url) &&
                !(Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) && uri.Scheme is "http" or "https"))
                yield return new ValidationResult($"{name} must be an absolute http or https URL.", [name]);
    }
}
