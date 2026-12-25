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

using System.Buffers.Binary;
using System.IO.Compression;

namespace Constellation.Server.SCMT.Archives;

/// <summary>
///     The pixel formats of a <c>.peak</c> image, stored by numeric value.
/// </summary>
public enum PeakPixelFormat
{
    /// <summary>
    ///     One alpha byte per pixel.
    /// </summary>
    Alpha = 0x1906,
    /// <summary>
    ///     Three bytes per pixel in red, green, blue order.
    /// </summary>
    Rgb = 0x1907,
    /// <summary>
    ///     Four bytes per pixel in red, green, blue, alpha order.
    /// </summary>
    Rgba = 0x1908,
}

/// <summary>
///     A decoded <c>.peak</c> image.
/// </summary>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
/// <param name="Format">The pixel format.</param>
/// <param name="Pixels">The tightly packed pixel rows, top row first.</param>
public sealed record PeakBitmap(int Width, int Height, PeakPixelFormat Format, byte[] Pixels);

/// <summary>
///     Encodes and decodes <c>.peak</c> image archives.
/// </summary>
public static class PeakImage
{
    /// <summary>
    ///     The file extension, including the dot.
    /// </summary>
    public const string Extension = ".peak";

    private const ushort ArchiveMagic = 1998;
    private const int ChunkHeaderLength = 8;
    private const int ChunkSize = 100 * 1024;
    private const byte CloseTag = 0xF8;
    private const byte Escape = 0xFE;
    private const int HeaderLength = 36;
    private const ushort HeaderMarker = 0x30;
    private const ushort ImageArchiveKind = 5;
    private const int MaxDecodedLength = 256 * 1024 * 1024;
    private const byte OpenTag = 0x07;
    private const uint StoredChunk = uint.MaxValue;
    private const uint WriterVersion = 0x0012_0101;

    private static readonly byte[] ArchiveName = [.. "Peak_Image"u8];

    /// <summary>
    ///     Gets the number of bytes in one pixel.
    /// </summary>
    /// <param name="format">The pixel format.</param>
    /// <returns>The byte count.</returns>
    public static int BytesPerPixel(PeakPixelFormat format) => format switch
    {
        PeakPixelFormat.Alpha => 1,
        PeakPixelFormat.Rgb => 3,
        _ => 4,
    };

    /// <summary>
    ///     Decodes a <c>.peak</c> image.
    /// </summary>
    /// <param name="content">The file content.</param>
    /// <returns>
    ///     The bitmap, or <see langword="null" /> when the content is not an image archive or holds no supported pixels.
    /// </returns>
    /// <exception cref="InvalidDataException">The archive is truncated, malformed or too large to decode.</exception>
    public static PeakBitmap? Decode(ReadOnlySpan<byte> content)
    {
        if (content.Length < HeaderLength ||
            BinaryPrimitives.ReadUInt16LittleEndian(content) != ImageArchiveKind ||
            BinaryPrimitives.ReadUInt16LittleEndian(content[2..]) != ArchiveMagic) return null;

        byte[] payload = Inflate(content[HeaderLength..]);
        int width = 0, height = 0;
        PeakPixelFormat? format = null;
        byte[]? pixels = null;
        int position = 0;
        while (NextOpenTag(payload, ref position) is { } tag)
            switch (tag)
            {
                case Tag.Size:
                    byte[] size = Unescape(payload, ref position, 8);
                    width  = BinaryPrimitives.ReadInt32LittleEndian(size);
                    height = BinaryPrimitives.ReadInt32LittleEndian(size.AsSpan(4));
                    break;
                case Tag.Format:
                    int value = BinaryPrimitives.ReadInt32LittleEndian(Unescape(payload, ref position, 4));
                    format = Enum.IsDefined((PeakPixelFormat)value)
                        ? (PeakPixelFormat)value
                        : null;
                    break;
                case Tag.Pixels when format is { } f && width > 0 && height > 0:
                    pixels = ReadPixels(payload, ref position, width, height, f);
                    break;
                case Tag.Root or Tag.Image or Tag.ImageList or Tag.Pixels or Tag.ImageCount or Tag.SourceSize or Tag.Flags or
                    Tag.ArchiveVersion:
                    break;
            }

        return pixels is null
            ? null
            : new PeakBitmap(width, height, format!.Value, pixels);
    }

    /// <summary>
    ///     Encodes pixels as a <c>.peak</c> image.
    /// </summary>
    /// <param name="pixels">The tightly packed pixel rows, top row first.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="format">The pixel format.</param>
    /// <returns>The file content.</returns>
    /// <exception cref="ArgumentException">A dimension is not positive or the pixel length does not match.</exception>
    public static byte[] Encode(ReadOnlySpan<byte> pixels, int width, int height, PeakPixelFormat format)
    {
        int stride = width * BytesPerPixel(format);
        if (width <= 0 || height <= 0 || pixels.Length != stride * height)
            throw new ArgumentException($"Expected {height} rows of {stride} bytes.", nameof(pixels));

        using MemoryStream payload = new(pixels.Length + pixels.Length / 64 + 128);
        Open(payload, Tag.Root);
        Element(payload, Tag.ArchiveVersion, Int32(4));
        Open(payload, Tag.ImageList);
        Open(payload, Tag.Image);
        Element(payload, Tag.Size, [.. Int32(width), .. Int32(height)]);
        Element(payload, Tag.Format, Int32((int)format));
        Open(payload, Tag.Pixels);
        for (int row = height - 1; row >= 0; row--) WriteEscaped(payload, pixels.Slice(row * stride, stride));
        Close(payload, Tag.Pixels);
        Element(payload, Tag.SourceSize, [.. Int32(width), .. Int32(height)]);
        Close(payload, Tag.Image);
        Close(payload, Tag.ImageList);
        Element(payload, Tag.ImageCount, Int32(1));
        Element(payload, Tag.Flags, [0]);
        Close(payload, Tag.Root);

        using MemoryStream file = new((int)payload.Length / 2 + HeaderLength);
        WriteHeader(file);
        ReadOnlySpan<byte> data = payload.GetBuffer().AsSpan(0, (int)payload.Length);
        for (int offset = 0; offset < data.Length; offset += ChunkSize)
            WriteChunk(file, data.Slice(offset, Math.Min(ChunkSize, data.Length - offset)));
        return file.ToArray();
    }

    private static void Close(Stream stream, Tag tag) => stream.Write([Escape, CloseTag, (byte)~(byte)tag]);

    private static void Element(Stream stream, Tag tag, ReadOnlySpan<byte> content)
    {
        Open(stream, tag);
        WriteEscaped(stream, content);
        Close(stream, tag);
    }

    private static byte[] Inflate(ReadOnlySpan<byte> chunks)
    {
        using MemoryStream payload = new(chunks.Length * 3);
        while (chunks.Length > 0)
        {
            if (chunks.Length < ChunkHeaderLength) throw new InvalidDataException("The image archive is truncated.");

            int length = BinaryPrimitives.ReadInt32LittleEndian(chunks);
            if (length < 0 || length > chunks.Length - ChunkHeaderLength)
                throw new InvalidDataException("The image archive is truncated.");

            InflateChunk(payload, chunks.Slice(ChunkHeaderLength, length),
                BinaryPrimitives.ReadUInt32LittleEndian(chunks[4..]) == StoredChunk);
            if (payload.Length > MaxDecodedLength) throw new InvalidDataException("The image archive is too large to decode.");

            chunks = chunks[(ChunkHeaderLength + length)..];
        }

        return payload.ToArray();
    }

    private static void InflateChunk(Stream payload, ReadOnlySpan<byte> chunk, bool stored)
    {
        if (stored)
        {
            payload.Write(chunk);
            return;
        }

        using ZLibStream inflater = new(new MemoryStream([.. chunk], false), CompressionMode.Decompress);
        Span<byte> buffer = stackalloc byte[16 * 1024];
        for (int read; payload.Length <= MaxDecodedLength && (read = inflater.Read(buffer)) > 0;) payload.Write(buffer[..read]);
    }

    private static byte[] Int32(int value)
    {
        byte[] bytes = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, value);
        return bytes;
    }

    private static Tag? NextOpenTag(byte[] payload, ref int position)
    {
        while (position + 2 < payload.Length)
        {
            if (payload[position] != Escape)
            {
                position++;
                continue;
            }

            byte kind = payload[position + 1];
            position += kind switch
            {
                Escape => 2,
                OpenTag or CloseTag => 3,
                _ => 1,
            };
            if (kind == OpenTag) return (Tag)payload[position - 1];
        }

        return null;
    }

    private static void Open(Stream stream, Tag tag) => stream.Write([Escape, OpenTag, (byte)tag]);

    private static byte[] ReadPixels(byte[] payload, ref int position, int width, int height, PeakPixelFormat format)
    {
        long length = (long)width * BytesPerPixel(format) * height;
        if (length > MaxDecodedLength) throw new InvalidDataException("The image is too large to decode.");

        int stride = width * BytesPerPixel(format);

        byte[] bottomUp = Unescape(payload, ref position, (int)length);
        byte[] topDown = new byte[length];
        for (int row = 0; row < height; row++)
            bottomUp.AsSpan((height - 1 - row) * stride, stride).CopyTo(topDown.AsSpan(row * stride));
        return topDown;
    }

    private static byte[] Unescape(byte[] payload, ref int position, int length)
    {
        byte[] content = new byte[length];
        int written = 0;
        while (written < length)
        {
            if (position >= payload.Length) throw new InvalidDataException("The image archive is truncated.");

            byte value = payload[position++];
            if (value == Escape)
            {
                if (position >= payload.Length || payload[position] != Escape)
                    throw new InvalidDataException("An image archive element is shorter than expected.");

                position++;
            }

            content[written++] = value;
        }

        return content;
    }

    private static void WriteChunk(Stream file, ReadOnlySpan<byte> chunk)
    {
        using MemoryStream compressed = new(chunk.Length);
        using (ZLibStream deflater = new(compressed, CompressionLevel.Optimal, true))
        {
            deflater.Write(chunk);
        }

        Span<byte> header = stackalloc byte[ChunkHeaderLength];
        if (compressed.Length < chunk.Length)
        {
            BinaryPrimitives.WriteInt32LittleEndian(header, (int)compressed.Length);
            BinaryPrimitives.WriteInt32BigEndian(header[4..], (int)compressed.Length);
            file.Write(header);
            file.Write(compressed.GetBuffer().AsSpan(0, (int)compressed.Length));
        }
        else
        {
            BinaryPrimitives.WriteInt32LittleEndian(header, chunk.Length);
            BinaryPrimitives.WriteUInt32LittleEndian(header[4..], StoredChunk);
            file.Write(header);
            file.Write(chunk);
        }
    }

    private static void WriteEscaped(Stream stream, ReadOnlySpan<byte> content)
    {
        while (content.IndexOf(Escape) is >= 0 and var index)
        {
            stream.Write(content[..(index + 1)]);
            stream.WriteByte(Escape);
            content = content[(index + 1)..];
        }

        stream.Write(content);
    }

    private static void WriteHeader(Stream file)
    {
        Span<byte> header = stackalloc byte[HeaderLength];
        BinaryPrimitives.WriteUInt16LittleEndian(header, ImageArchiveKind);
        BinaryPrimitives.WriteUInt16LittleEndian(header[2..], ArchiveMagic);
        ArchiveName.CopyTo(header[4..22]);
        BinaryPrimitives.WriteUInt16LittleEndian(header[22..], HeaderMarker);
        BinaryPrimitives.WriteInt32LittleEndian(header[28..], ChunkSize);
        BinaryPrimitives.WriteUInt32LittleEndian(header[32..], WriterVersion);
        file.Write(header);
    }

    private enum Tag : byte
    {
        Root = 0x00,
        Size = 0x01,
        Format = 0x02,
        Image = 0x03,
        ImageList = 0x04,
        Pixels = 0x06,
        ImageCount = 0x07,
        SourceSize = 0x11,
        Flags = 0x62,
        ArchiveVersion = 0x6C,
    }
}
