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

using Microsoft.AspNetCore.Components;

namespace Constellation.Server.SCMT.Components;

/// <summary>
///     The base of components that show a status message.
/// </summary>
public abstract class StatusComponentBase : ComponentBase
{
    /// <summary>
    ///     The status message, or <see langword="null" /> to show none.
    /// </summary>
    protected string? Status;
    /// <summary>
    ///     Whether the status message reports an error.
    /// </summary>
    protected bool StatusError;

    /// <summary>
    ///     Sets the status message.
    /// </summary>
    /// <param name="message">The message to show.</param>
    /// <param name="error">Whether the message reports an error.</param>
    protected void SetStatus(string message, bool error = false) => (this.Status, this.StatusError) = (message, error);
}
