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

namespace Constellation.Core.Shared.Configuration;

/// <summary>
///     Represents a rectangle in frame coordinates, where 1 is the full width or height.
/// </summary>
/// <param name="X">The left edge as a fraction of the frame width.</param>
/// <param name="Y">The top edge as a fraction of the frame height.</param>
/// <param name="Width">The width as a fraction of the frame width.</param>
/// <param name="Height">The height as a fraction of the frame height.</param>
public readonly record struct FrameRegion(double X, double Y, double Width, double Height)
{
    /// <summary>
    ///     Whether the region has a positive size and lies within the frame.
    /// </summary>
    public bool IsValid => this is { X: >= 0, Y: >= 0, Width: > 0, Height: > 0 } &&
                           this.X + this.Width <= 1 &&
                           this.Y + this.Height <= 1;
}
