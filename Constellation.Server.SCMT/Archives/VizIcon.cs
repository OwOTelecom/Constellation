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

using System.Globalization;
using System.Text;

namespace Constellation.Server.SCMT.Archives;

/// <summary>
///     A decoded <c>.icon</c> image.
/// </summary>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
/// <param name="Rgb">The packed pixels, three bytes each in red, green, blue order.</param>
public sealed record VizIconBitmap(int Width, int Height, byte[] Rgb);

/// <summary>
///     Encodes and decodes <c>.icon</c> files, which are binary PPM images.
/// </summary>
public static class VizIcon
{
    /// <summary>
    ///     The file extension, including the dot.
    /// </summary>
    public const string Extension = ".icon";

    /// <summary>
    ///     Decodes an <c>.icon</c> file.
    /// </summary>
    /// <param name="content">The file content.</param>
    /// <returns>
    ///     The bitmap, or <see langword="null" /> when the content is invalid or over 4096 pixels on a side.
    /// </returns>
    public static VizIconBitmap? Decode(ReadOnlySpan<byte> content)
    {
        if (content is not [(byte)'P', (byte)'6', ..]) return null;

        int position = 2;
        int? width = Field(content, ref position);
        int? height = Field(content, ref position);
        int? max = Field(content, ref position);
        if (width is not (> 0 and <= 4096) ||
            height is not (> 0 and <= 4096) ||
            max != 255 ||
            position >= content.Length) return null;

        int length = width.Value * height.Value * 3;
        position++;
        return content.Length - position < length
            ? null
            : new VizIconBitmap(width.Value, height.Value, [.. content.Slice(position, length)]);
    }

    /// <summary>
    ///     Encodes pixels as an <c>.icon</c> file.
    /// </summary>
    /// <param name="rgb">The packed pixels, three bytes each in red, green, blue order.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns>The file content.</returns>
    /// <exception cref="ArgumentException">A dimension is not positive or the pixel length does not match.</exception>
    public static byte[] Encode(ReadOnlySpan<byte> rgb, int width, int height)
    {
        if (width <= 0 || height <= 0 || rgb.Length != width * height * 3)
            throw new ArgumentException($"Expected {height} rows of {width * 3} bytes.", nameof(rgb));

        return [.. Encoding.ASCII.GetBytes(string.Create(CultureInfo.InvariantCulture, $"P6 {width} {height} 255 ")), .. rgb];
    }

    private static int? Field(ReadOnlySpan<byte> content, ref int position)
    {
        while (position < content.Length && char.IsWhiteSpace((char)content[position])) position++;

        int start = position, value = 0;
        while (position < content.Length && char.IsAsciiDigit((char)content[position]) && position - start < 6)
            value = value * 10 + (content[position++] - '0');
        return position > start
            ? value
            : null;
    }
}
