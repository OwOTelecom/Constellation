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
///     Defines the method names and path of the Video server hub.
/// </summary>
public static class VideoHubMethods
{
    /// <summary>
    ///     The client method that runs an <see cref="ExecRequest" />.
    /// </summary>
    public const string Exec = "Exec";
    /// <summary>
    ///     The path of the hub.
    /// </summary>
    public const string Path = "/hubs/video";
    /// <summary>
    ///     The server method that streams transport stream chunks.
    /// </summary>
    public const string Subscribe = "Subscribe";
}
