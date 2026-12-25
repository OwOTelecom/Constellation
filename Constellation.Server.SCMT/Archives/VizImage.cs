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

using SkiaSharp;

namespace Constellation.Server.SCMT.Archives;

/// <summary>
///     The ways to fit a source image to the output size.
/// </summary>
public enum VizImageFit
{
    /// <summary>
    ///     Fills the output and ignores the aspect ratio.
    /// </summary>
    Stretch,
    /// <summary>
    ///     Shows the whole image, centered with empty borders.
    /// </summary>
    Contain,
    /// <summary>
    ///     Fills the output and crops the overflow evenly.
    /// </summary>
    Cover,
}

/// <summary>
///     The options for converting an image to Viz files.
/// </summary>
/// <param name="Width">The output width in pixels, or <see langword="null" /> for the source width.</param>
/// <param name="Height">The output height in pixels, or <see langword="null" /> for the source height.</param>
/// <param name="Fit">How the image fits the output size.</param>
/// <param name="KeepAlpha">Whether to keep transparency instead of using a black background.</param>
public sealed record VizImageOptions(int? Width, int? Height, VizImageFit Fit, bool KeepAlpha);

/// <summary>
///     The pair of Viz files created from one image.
/// </summary>
/// <param name="Peak">The <c>.peak</c> file content.</param>
/// <param name="Icon">The <c>.icon</c> thumbnail content.</param>
public sealed record VizImageFiles(byte[] Peak, byte[] Icon);

/// <summary>
///     Converts images to Viz files and previews them.
/// </summary>
public static class VizImage
{
    /// <summary>
    ///     The largest output width or height, in pixels.
    /// </summary>
    public const int MaxDimension = 8192;

    private const int BytesPerRgba = 4;

    private static readonly SKSamplingOptions Sampling = new(SKFilterMode.Linear, SKMipmapMode.Linear);

    /// <summary>
    ///     Converts an image to a <c>.peak</c> file and its 64 by 64 pixel icon.
    /// </summary>
    /// <param name="source">The PNG, JPEG, WebP, BMP or GIF content.</param>
    /// <param name="options">The conversion options.</param>
    /// <returns>The converted files.</returns>
    /// <exception cref="InvalidDataException">
    ///     The source is not a supported image or the output size is out of range.
    /// </exception>
    public static VizImageFiles Create(byte[] source, VizImageOptions options)
    {
        using SKBitmap decoded = SKBitmap.Decode(source) ??
                                 throw new InvalidDataException("The file isn't a PNG, JPEG, WebP, BMP or GIF image.");
        using SKImage image = SKImage.FromBitmap(decoded);
        int width = options.Width ?? image.Width, height = options.Height ?? image.Height;
        if (width is <= 0 or > MaxDimension || height is <= 0 or > MaxDimension)
            throw new InvalidDataException($"The output size must be between 1 and {MaxDimension} pixels on each side.");

        using SKBitmap frame = Render(image, width, height, options.Fit, options.KeepAlpha
            ? SKColors.Transparent
            : SKColors.Black);
        byte[] rgba = ReadStraightRgba(frame);
        PeakPixelFormat format = options.KeepAlpha && HasTransparency(rgba) || width * 3 % 4 != 0
            ? PeakPixelFormat.Rgba
            : PeakPixelFormat.Rgb;
        byte[] pixels = format == PeakPixelFormat.Rgba
            ? rgba
            : ToRgb(rgba);
        return new VizImageFiles(PeakImage.Encode(pixels, width, height, format), CreateIcon(frame));
    }

    /// <summary>
    ///     Determines whether a file name has a Viz image extension.
    /// </summary>
    /// <param name="name">The file name.</param>
    /// <returns><see langword="true" /> for <c>.peak</c> and <c>.icon</c> files.</returns>
    public static bool IsVizFile
        (string name) => Path.GetExtension(name).ToLowerInvariant() is PeakImage.Extension or VizIcon.Extension;

    /// <summary>
    ///     Renders a Viz file as a PNG.
    /// </summary>
    /// <param name="destination">The file name or path whose extension selects the decoder.</param>
    /// <param name="content">The Viz file content.</param>
    /// <returns>
    ///     The PNG content, or <see langword="null" /> when the file is invalid, unsupported or too large.
    /// </returns>
    public static byte[]? Preview(string destination, ReadOnlySpan<byte> content)
    {
        try
        {
            return Path.GetExtension(destination).ToLowerInvariant() switch
            {
                VizIcon.Extension when VizIcon.Decode(content) is { } icon =>
                    Png(icon.Width, icon.Height, ToRgba(icon.Rgb, PeakPixelFormat.Rgb)),
                PeakImage.Extension when PeakImage.Decode(content) is { } peak && (long)peak.Width * peak.Height <= 4096 * 4096 =>
                    Png(peak.Width, peak.Height, ToRgba(peak.Pixels, peak.Format)),
                _ => null,
            };
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    private static byte[] CreateIcon(SKBitmap frame)
    {
        const int size = 64;
        float scale = Math.Min((float)size / frame.Width, (float)size / frame.Height);
        int width = Math.Max(1, (int)(frame.Width * scale)), height = Math.Max(1, (int)(frame.Height * scale));
        int left = (size - width) / 2, top = (size - height) / 2;

        using SKBitmap icon = new(size, size, SKColorType.Rgba8888, SKAlphaType.Premul);
        using (SKCanvas canvas = new(icon))
        using (SKImage image = SKImage.FromBitmap(frame))
        {
            canvas.Clear(new SKColor(0xD1, 0xD1, 0xD1));
            canvas.DrawImage(image, SKRect.Create(left, top, width, height), Sampling);
        }

        return VizIcon.Encode(ToRgb(ReadStraightRgba(icon)), size, size);
    }

    private static bool HasTransparency(ReadOnlySpan<byte> rgba)
    {
        for (int i = BytesPerRgba - 1; i < rgba.Length; i += BytesPerRgba)
            if (rgba[i] != byte.MaxValue)
                return true;

        return false;
    }

    private static (SKRect Source, SKRect Destination) Layout
        (int sourceWidth, int sourceHeight, int width, int height, VizImageFit fit)
    {
        SKRect whole = SKRect.Create(sourceWidth, sourceHeight), output = SKRect.Create(width, height);
        float contain = Math.Min((float)width / sourceWidth, (float)height / sourceHeight);
        float cover = Math.Max((float)width / sourceWidth, (float)height / sourceHeight);
        return fit switch
        {
            VizImageFit.Contain => (whole, SKRect.Create((width - sourceWidth * contain) / 2,
                (height - sourceHeight * contain) / 2, sourceWidth * contain, sourceHeight * contain)),
            VizImageFit.Cover => (SKRect.Create((sourceWidth - width / cover) / 2, (sourceHeight - height / cover) / 2,
                width / cover, height / cover), output),
            _ => (whole, output),
        };
    }

    private static byte[] Png(int width, int height, byte[] rgba)
    {
        using SKImage image =
            SKImage.FromPixelCopy(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Unpremul), rgba);
        using SKData png = image.Encode(SKEncodedImageFormat.Png, 100);
        return png.ToArray();
    }

    private static byte[] ReadStraightRgba(SKBitmap bitmap)
    {
        SKImageInfo info = new(bitmap.Width, bitmap.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        byte[] rgba = new byte[info.BytesSize];
        using SKImage image = SKImage.FromBitmap(bitmap);
        using SKBitmap straight = new(info);
        if (!image.ReadPixels(info, straight.GetPixels(), info.RowBytes))
            throw new InvalidDataException("The image couldn't be converted to RGBA.");

        straight.GetPixelSpan().CopyTo(rgba);
        return rgba;
    }

    private static SKBitmap Render(SKImage image, int width, int height, VizImageFit fit, SKColor background)
    {
        SKBitmap frame = new(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using SKCanvas canvas = new(frame);
        canvas.Clear(background);
        (SKRect source, SKRect destination) = Layout(image.Width, image.Height, width, height, fit);
        canvas.DrawImage(image, source, destination, Sampling);
        return frame;
    }

    private static byte[] ToRgb(ReadOnlySpan<byte> rgba)
    {
        byte[] rgb = new byte[rgba.Length / BytesPerRgba * 3];
        for (int from = 0, to = 0; from < rgba.Length; from += BytesPerRgba, to += 3)
            rgba.Slice(from, 3).CopyTo(rgb.AsSpan(to));
        return rgb;
    }

    private static byte[] ToRgba(byte[] pixels, PeakPixelFormat format)
    {
        if (format == PeakPixelFormat.Rgba) return pixels;

        int count = pixels.Length / PeakImage.BytesPerPixel(format);
        byte[] rgba = new byte[count * BytesPerRgba];
        for (int i = 0; i < count; i++)
        {
            Span<byte> pixel = rgba.AsSpan(i * BytesPerRgba, BytesPerRgba);
            if (format == PeakPixelFormat.Alpha)
            {
                pixel[..3].Fill(byte.MaxValue);
                pixel[3] = pixels[i];
            }
            else
            {
                pixels.AsSpan(i * 3, 3).CopyTo(pixel);
                pixel[3] = byte.MaxValue;
            }
        }

        return rgba;
    }
}
