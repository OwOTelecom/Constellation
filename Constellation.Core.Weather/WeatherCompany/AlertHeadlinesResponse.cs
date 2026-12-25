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
///     The response from <see cref="AlertEndpoints.Headlines" /> and <see cref="AlertEndpoints.HeadlinesPage" />.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class AlertHeadlinesResponse
{
    /// <summary>
    ///     The paging metadata.
    /// </summary>
    public AlertHeadlinesMetadata? Metadata { get; set; }

    /// <summary>
    ///     The alert headlines on this page.
    /// </summary>
    public AlertHeadline[]? Alerts { get; set; }
}

/// <summary>
///     The paging metadata of an <see cref="AlertHeadlinesResponse" />.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class AlertHeadlinesMetadata
{
    /// <summary>
    ///     The token for the next page, or <see langword="null" /> on the last page.
    /// </summary>
    public long? Next { get; set; }
}
