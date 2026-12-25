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
///     A summary of a weather alert.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class AlertHeadline
{
    /// <summary>
    ///     The key used to request the alert from <see cref="AlertEndpoints.Detail" />.
    /// </summary>
    public string? DetailKey { get; set; }

    /// <summary>
    ///     The message type code, where <c>3</c> is a cancellation.
    /// </summary>
    public int? MessageTypeCode { get; set; }

    /// <summary>
    ///     The message type, where <c>Cancel</c> is a cancellation.
    /// </summary>
    public string? MessageType { get; set; }

    /// <summary>
    ///     The phenomena code.
    /// </summary>
    public string? Phenomena { get; set; }

    /// <summary>
    ///     The significance code.
    /// </summary>
    public string? Significance { get; set; }

    /// <summary>
    ///     The event tracking number, which is blank or all zeros for untracked events.
    /// </summary>
    public string? EventTrackingNumber { get; set; }

    /// <summary>
    ///     The code of the issuing office.
    /// </summary>
    public string? OfficeCode { get; set; }

    /// <summary>
    ///     The description of the event.
    /// </summary>
    public string? EventDescription { get; set; }

    /// <summary>
    ///     The identifier of the affected area.
    /// </summary>
    public string? AreaId { get; set; }

    /// <summary>
    ///     The headline text.
    /// </summary>
    public string? HeadlineText { get; set; }

    /// <summary>
    ///     The alert identifier.
    /// </summary>
    public string? Identifier { get; set; }

    /// <summary>
    ///     The Unix timestamp at which the alert was processed.
    /// </summary>
    public long? ProcessTimeUtc { get; set; }

    /// <summary>
    ///     The Unix timestamp at which the alert message expires.
    /// </summary>
    public long? ExpireTimeUtc { get; set; }

    /// <summary>
    ///     The Unix timestamp at which the event ends.
    /// </summary>
    public long? EndTimeUtc { get; set; }
}
