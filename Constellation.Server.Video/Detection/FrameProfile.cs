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

using Constellation.Core.Shared.Configuration;

namespace Constellation.Server.Video.Detection;

/// <summary>
///     Scores frames against regions of a reference image.
/// </summary>
public sealed class FrameProfile
{
    /// <summary>
    ///     The number of bytes in an RGB24 pixel.
    /// </summary>
    public const int BytesPerPixel = 3;

    private readonly byte[] reference;
    private readonly int[][] regions;

    private int Width { get; }

    private int Height { get; }

    /// <summary>
    ///     The size of a frame in bytes.
    /// </summary>
    public int FrameSize => this.reference.Length;

    /// <summary>
    ///     Creates a profile from a reference image.
    /// </summary>
    /// <param name="width">The frame width in pixels.</param>
    /// <param name="height">The frame height in pixels.</param>
    /// <param name="reference">The RGB24 pixels of the reference image.</param>
    /// <param name="regions">The regions to compare.</param>
    /// <param name="mask">One byte for each pixel. Pixels with a zero byte are ignored.</param>
    /// <exception cref="ArgumentOutOfRangeException">The width or height is not positive.</exception>
    /// <exception cref="ArgumentException">
    ///     A buffer has the wrong size, there are no regions, or a region is invalid or fully masked.
    /// </exception>
    public FrameProfile(int width, int height, byte[] reference, IEnumerable<FrameRegion> regions, byte[] mask)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (reference.Length != width * height * BytesPerPixel)
            throw new ArgumentException($"The reference must be {width}x{height} RGB24.", nameof(reference));
        if (mask.Length != width * height)
            throw new ArgumentException($"The mask must have one byte for each of the {width}x{height} pixels.",
                nameof(mask));

        this.Width     = width;
        this.Height    = height;
        this.reference = reference;
        this.regions   = [.. regions.Select(region => this.Offsets(region, mask))];
        if (this.regions.Length == 0) throw new ArgumentException("At least one region is required.", nameof(regions));
    }

    /// <summary>
    ///     Scores how far a frame differs from the reference.
    /// </summary>
    /// <param name="frame">The RGB24 pixels of the frame.</param>
    /// <returns>The mean absolute channel difference of the worst region, from 0 for identical to 255.</returns>
    /// <exception cref="ArgumentException">The frame has the wrong size.</exception>
    public double Score(ReadOnlySpan<byte> frame)
    {
        if (frame.Length != this.FrameSize)
            throw new ArgumentException($"The frame must be {this.Width}x{this.Height} RGB24.", nameof(frame));

        ReadOnlySpan<byte> @ref = this.reference;
        double worst = 0;
        // ReSharper disable once LoopCanBeConvertedToQuery
        foreach (int[] offsets in this.regions)
        {
            long sum = 0;
            foreach (int o in offsets)
                sum += Math.Abs(frame[o] - @ref[o]) +
                       Math.Abs(frame[o + 1] - @ref[o + 1]) +
                       Math.Abs(frame[o + 2] - @ref[o + 2]);

            worst = Math.Max(worst, (double)sum / (offsets.Length * BytesPerPixel));
        }

        return worst;
    }

    private int[] Offsets(FrameRegion region, byte[] mask)
    {
        if (!region.IsValid) throw new ArgumentException($"Region {region} does not lie within the frame.");

        int left = Math.Min(this.Width - 1, (int)(region.X * this.Width));
        int top = Math.Min(this.Height - 1, (int)(region.Y * this.Height));
        int right = Math.Clamp((int)Math.Ceiling((region.X + region.Width) * this.Width), left + 1, this.Width);
        int bottom = Math.Clamp((int)Math.Ceiling((region.Y + region.Height) * this.Height), top + 1, this.Height);

        List<int> offsets = [];
        for (int y = top; y < bottom; y++)
        for (int pixel = y * this.Width + left, end = pixel - left + right; pixel < end; pixel++)
            if (mask[pixel] != 0)
                offsets.Add(pixel * BytesPerPixel);

        return offsets.Count != 0
            ? [.. offsets]
            : throw new ArgumentException($"Region {region} has no pixels left after masking.");
    }
}
