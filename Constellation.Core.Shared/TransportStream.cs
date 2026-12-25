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

namespace Constellation.Core.Shared;

/// <summary>
///     Reads timing information from MPEG transport stream packets.
/// </summary>
public static class TransportStream
{
    /// <summary>
    ///     The size of a transport stream packet in bytes.
    /// </summary>
    public const int PacketSize = 188;

    /// <summary>
    ///     The frequency of the program clock reference (PCR).
    /// </summary>
    public const long PcrClockHz = 27_000_000;

    /// <summary>
    ///     The value at which the PCR wraps to zero.
    /// </summary>
    public const long PcrModulus = PtsModulus * 300;

    /// <summary>
    ///     The frequency of presentation timestamps (PTS).
    /// </summary>
    public const long PtsClockHz = 90_000;

    /// <summary>
    ///     The value at which a PTS wraps to zero.
    /// </summary>
    public const long PtsModulus = 1L << 33;

    /// <summary>
    ///     Reads the first PCR in a chunk, regardless of its packet identifier.
    /// </summary>
    /// <param name="chunk">The data to search, which must start on a packet boundary.</param>
    /// <param name="pcr">The PCR in 27 MHz ticks, or 0 when none is found.</param>
    /// <param name="offset">The byte offset of the packet that holds the PCR, or 0 when none is found.</param>
    /// <returns><see langword="true" /> when a PCR is found.</returns>
    public static bool TryReadPcr(ReadOnlySpan<byte> chunk, out long pcr, out int offset)
    {
        for (offset = 0; offset + PacketSize <= chunk.Length; offset += PacketSize)
        {
            ReadOnlySpan<byte> packet = chunk.Slice(offset, PacketSize);

            if (packet[0] != 0x47 || (packet[3] & 0x20) == 0 || packet[4] < 7 || (packet[5] & 0x10) == 0)
                continue;

            ulong field = BinaryPrimitives.ReadUInt64BigEndian(packet[6..]);
            pcr = (long)(field >> 31) * 300 + (long)(field >> 16 & 0x1FF);
            return true;
        }

        pcr    = 0;
        offset = 0;
        return false;
    }

    /// <summary>
    ///     Reads the first PTS of a stream in a chunk.
    /// </summary>
    /// <param name="chunk">The data to search, which must start on a packet boundary.</param>
    /// <param name="pid">The packet identifier of the stream.</param>
    /// <param name="pts">The PTS in 90 kHz ticks, or 0 when none is found.</param>
    /// <returns><see langword="true" /> when a PTS is found.</returns>
    public static bool TryReadPts(ReadOnlySpan<byte> chunk, int pid, out long pts)
    {
        for (int offset = 0; offset + PacketSize <= chunk.Length; offset += PacketSize)
        {
            ReadOnlySpan<byte> packet = chunk.Slice(offset, PacketSize);

            if (packet[0] != 0x47 ||
                (packet[1] & 0x40) == 0 ||
                ((packet[1] & 0x1F) << 8 | packet[2]) != pid ||
                (packet[3] & 0x10) == 0)
                continue;

            int start = (packet[3] & 0x20) != 0
                ? 5 + packet[4]
                : 4;
            if (start + 14 > PacketSize) continue;

            ReadOnlySpan<byte> pes = packet[start..];
            if (pes is not [0, 0, 1, ..] || (pes[7] & 0x80) == 0 || pes[8] < 5) continue;

            pts = (long)(pes[9] & 0x0E) << 29 |
                  (long)pes[10] << 22 |
                  (long)(pes[11] & 0xFE) << 14 |
                  (long)pes[12] << 7 |
                  (long)pes[13] >> 1;
            return true;
        }

        pts = 0;
        return false;
    }
}
