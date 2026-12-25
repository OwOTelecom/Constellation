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

namespace Constellation.Core.Shared;

/// <summary>
///     Provides the embedded cue reference image used when a feed has no uploaded one.
/// </summary>
public static class BuiltInCueReference
{
    /// <summary>
    ///     The file name of the image.
    /// </summary>
    public const string Name = "National_LF_Reference.png";

    /// <summary>
    ///     The encoded image bytes.
    /// </summary>
    public static byte[] Content { get; } = BuiltInOverlays.Read($"Cues/{Name}");
}
