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

namespace Constellation.Server.Moon.Alerts;

/// <summary>
///     The priority and presentation of an alert type.
/// </summary>
/// <param name="Priority">The rank of the alert. Higher values come first.</param>
/// <param name="VisualStyle">The visual style written to bulletins.</param>
/// <param name="AudioStyle">The audio style written to bulletins.</param>
/// <param name="HeadlinePriority">
///     The rank among headlines, or <see langword="null" /> to use <paramref name="Priority" />.
/// </param>
public sealed record AlertStyle(int Priority, int VisualStyle, int AudioStyle = 0, int? HeadlinePriority = null);
