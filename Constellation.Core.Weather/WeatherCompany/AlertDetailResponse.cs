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

namespace Constellation.Core.Weather.WeatherCompany;

/// <summary>
///     The response from <see cref="AlertEndpoints.Detail" />.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class AlertDetailResponse
{
    /// <summary>
    ///     The details of the alert.
    /// </summary>
    public AlertDetail? AlertDetail { get; set; }
}

/// <summary>
///     The details of a weather alert.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class AlertDetail
{
    /// <summary>
    ///     The alert texts.
    /// </summary>
    public AlertText[]? Texts { get; set; }
}

/// <summary>
///     The text of an alert in one language.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class AlertText
{
    /// <summary>
    ///     The language code of the text.
    /// </summary>
    public string? LanguageCode { get; set; }

    /// <summary>
    ///     The description of the alert.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    ///     The instructions for people affected by the alert.
    /// </summary>
    public string? Instruction { get; set; }

    /// <summary>
    ///     The overview, used when <see cref="Description" /> is blank.
    /// </summary>
    public string? Overview { get; set; }
}
