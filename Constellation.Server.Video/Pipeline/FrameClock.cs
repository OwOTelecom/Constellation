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

using Constellation.Core.Shared;
using Constellation.Core.Shared.Configuration;

namespace Constellation.Server.Video.Pipeline;

/// <summary>
///     Converts output frame indexes to PTS values and durations.
/// </summary>
/// <param name="options">The settings of the feed.</param>
/// <exception cref="FormatException">The configured frame rate is not valid.</exception>
public sealed class FrameClock(FeedSettings options)
{
    private long firstPts = -1;

    /// <summary>
    ///     The output frame rate in frames per second.
    /// </summary>
    public double Rate { get; } = options.Video.TryGetFrameRate(out double rate)
        ? rate
        : throw new FormatException($"FrameRate '{options.Video.FrameRate}' is not a valid frame rate.");

    /// <summary>
    ///     Records the first video PTS as the time of frame zero.
    /// </summary>
    /// <param name="chunk">The transport stream packets to search.</param>
    public void Observe(ReadOnlySpan<byte> chunk)
    {
        if (Volatile.Read(ref this.firstPts) < 0 &&
            TransportStream.TryReadPts(chunk, options.TransportStream.VideoPid, out long pts))
            Volatile.Write(ref this.firstPts, pts);
    }

    /// <summary>
    ///     Gets the PTS of a frame.
    /// </summary>
    /// <param name="frame">The index of the frame.</param>
    /// <returns>The wrapped PTS, or <see langword="null" /> when no video PTS was seen yet.</returns>
    public long? Pts(long frame) => Volatile.Read(ref this.firstPts) is >= 0 and var origin
        ? (origin + (long)Math.Round(frame * TransportStream.PtsClockHz / this.Rate)) % TransportStream.PtsModulus
        : null;

    /// <summary>
    ///     Gets the duration of a number of frames.
    /// </summary>
    /// <param name="frames">The number of frames.</param>
    /// <returns>The duration.</returns>
    public TimeSpan Span(long frames) => TimeSpan.FromSeconds(frames / this.Rate);
}
