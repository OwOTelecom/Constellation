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
using SkiaSharp;

namespace Constellation.Server.Video.Pipeline;

/// <summary>
///     A rectangle in the output frame, in pixels.
/// </summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
public readonly record struct VideoBox(int X, int Y, int Width, int Height);

/// <summary>
///     Reads the video window of overlay images.
/// </summary>
public static class OverlayImage
{
    /// <summary>
    ///     The offset of the alpha byte in an RGBA pixel.
    /// </summary>
    internal const int RgbaAlphaOffset = 3;
    /// <summary>
    ///     The number of bytes in an RGBA pixel.
    /// </summary>
    internal const int RgbaBytesPerPixel = 4;

    /// <summary>
    ///     Finds where the video goes in the output frame.
    /// </summary>
    /// <param name="name">The overlay name for error messages.</param>
    /// <param name="path">The path of the image.</param>
    /// <param name="explicitWindow">
    ///     The window in image pixels, or <see langword="null" /> to use the bounds of the fully transparent pixels.
    /// </param>
    /// <param name="width">The output width in pixels.</param>
    /// <param name="height">The output height in pixels.</param>
    /// <returns>The window scaled to the output and aligned to even pixels.</returns>
    /// <exception cref="InvalidOperationException">The image does not exist or has no usable window.</exception>
    /// <exception cref="InvalidDataException">The image could not be read.</exception>
    public static VideoBox Box(string name, string path, OverlayWindow? explicitWindow, int width, int height)
    {
        if (!File.Exists(path)) throw new InvalidOperationException($"Overlay image '{name}' does not exist.");

        using SKCodec codec = SKCodec.Create(path, out SKCodecResult result) ??
                              throw new InvalidDataException($"Overlay image '{name}' could not be read ({result}).");
        int imageWidth = codec.Info.Width;
        int imageHeight = codec.Info.Height;

        OverlayWindow window = explicitWindow ??
                               DetectTransparentWindow(codec, name) ??
                               throw new InvalidOperationException(
                                   $"Overlay image '{name}' has no fully transparent pixels, configure its window explicitly.");

        if (window.X + window.Width > imageWidth || window.Y + window.Height > imageHeight)
            throw new InvalidOperationException(
                $"Overlay window {window.Width}x{window.Height}+{window.X}+{window.Y} lies outside the " +
                $"{imageWidth}x{imageHeight} image '{name}'.");

        double scaleX = (double)width / imageWidth;
        double scaleY = (double)height / imageHeight;

        int left = FloorEven(window.X * scaleX);
        int top = FloorEven(window.Y * scaleY);
        int right = Math.Min(width, CeilEven((window.X + window.Width) * scaleX));
        int bottom = Math.Min(height, CeilEven((window.Y + window.Height) * scaleY));

        if (right - left < 2 || bottom - top < 2)
            throw new InvalidOperationException($"Overlay window of '{name}' is too small for the output.");

        return new VideoBox(left, top, right - left, bottom - top);

        static int FloorEven(double value) => (int)Math.Floor((value + 1e-6) / 2) * 2;
        static int CeilEven(double value) => (int)Math.Ceiling((value - 1e-6) / 2) * 2;
    }

    private static OverlayWindow? DetectTransparentWindow(SKCodec codec, string name)
    {
        SKImageInfo info = new(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        using SKBitmap bitmap = new();
        if (!bitmap.TryAllocPixels(info))
            throw new InvalidDataException($"Overlay image '{name}' is too large to decode.");

        SKCodecResult result = codec.GetPixels(info, bitmap.GetPixels());
        if (result != SKCodecResult.Success)
            throw new InvalidDataException($"Overlay image '{name}' could not be decoded ({result}).");

        ReadOnlySpan<byte> pixels = bitmap.GetPixelSpan();
        int rowBytes = bitmap.RowBytes;
        int left = info.Width, top = info.Height, right = -1, bottom = -1;
        for (int y = 0; y < info.Height; y++)
        for (int x = 0, i = y * rowBytes + RgbaAlphaOffset; x < info.Width; x++, i += RgbaBytesPerPixel)
        {
            if (pixels[i] != 0) continue;

            left   = Math.Min(left, x);
            right  = Math.Max(right, x);
            top    = Math.Min(top, y);
            bottom = Math.Max(bottom, y);
        }

        return right < 0
            ? null
            : new OverlayWindow
            {
                X      = left,
                Y      = top,
                Width  = right - left + 1,
                Height = bottom - top + 1,
            };
    }
}
