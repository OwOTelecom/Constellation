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

namespace Constellation.Server.Video.Detection;

/// <summary>
///     Detects a cue by comparing consecutive frames with reference profiles.
/// </summary>
/// <param name="hold">The profile that must match throughout the cue.</param>
/// <param name="leave">
///     The profile that must match first and then stop matching, or <see langword="null" /> to use only
///     <paramref name="hold" />.
/// </param>
/// <param name="threshold">The highest score that counts as a match.</param>
/// <param name="frames">The number of consecutive frames each phase must last.</param>
public sealed class FrameMatcher(FrameProfile hold, FrameProfile? leave, double threshold, int frames)
{
    private int held;
    private int run;
    private long start;

    /// <summary>
    ///     The lowest hold score since the last reset, or positive infinity before the first frame.
    /// </summary>
    public double BestScore { get; private set; } = double.PositiveInfinity;

    /// <summary>
    ///     Whether a cue was detected since the last reset.
    /// </summary>
    public bool Detected { get; private set; }

    /// <summary>
    ///     The expected frame size in bytes.
    /// </summary>
    public int FrameSize => hold.FrameSize;

    /// <summary>
    ///     Analyzes the next frame. Frames after a detection are ignored.
    /// </summary>
    /// <param name="frame">The RGB24 pixels of the frame.</param>
    /// <param name="index">The index of the frame.</param>
    /// <returns>
    ///     The index of the first frame of the cue when this frame confirms it. Otherwise <see langword="null" />.
    /// </returns>
    public long? Push(ReadOnlySpan<byte> frame, long index)
    {
        if (this.Detected) return null;

        double score = hold.Score(frame);
        this.BestScore = Math.Min(this.BestScore, score);

        if (score > threshold)
        {
            this.held = this.run = 0;
            return null;
        }

        if (leave?.Score(frame) <= threshold)
        {
            this.held++;
            this.run = 0;
            return null;
        }

        if (leave is not null && this.held < frames) return null;

        if (this.run++ == 0) this.start = index;
        if (this.run < frames) return null;

        this.Detected = true;
        return this.start;
    }

    /// <summary>
    ///     Clears the detection state and the best score.
    /// </summary>
    public void Reset()
    {
        this.held      = this.run = 0;
        this.BestScore = double.PositiveInfinity;
        this.Detected  = false;
    }
}
