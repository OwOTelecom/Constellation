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

using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Constellation.Core.Shared.Configuration;

namespace Constellation.Star.Receiver.Services;

/// <summary>
///     Sends a transport stream over UDP in datagrams of a fixed size.
/// </summary>
public sealed class TransportStreamEmitter : IDisposable
{
    private readonly byte[] datagram;
    private readonly SocketAddress destination;
    private readonly Socket socket;

    private int buffered;

    /// <summary>
    ///     Creates the socket and applies the unicast or multicast settings.
    /// </summary>
    /// <param name="options">The output settings.</param>
    public TransportStreamEmitter(UdpOutputOptions options)
    {
        IPAddress address = IPAddress.Parse(options.Address);
        this.destination = new IPEndPoint(address, options.Port).Serialize();
        this.datagram    = new byte[options.PacketSize];
        this.socket      = new Socket(address.AddressFamily, SocketType.Dgram, ProtocolType.Udp);

        try
        {
            Configure(this.socket, address, options);
        }
        catch
        {
            this.socket.Dispose();
            throw;
        }
    }

    /// <inheritdoc />
    public void Dispose() => this.socket.Dispose();

    /// <summary>
    ///     Sends all complete datagrams and buffers the remainder for the next call.
    /// </summary>
    /// <param name="data">The transport stream data.</param>
    public void Write(ReadOnlySpan<byte> data)
    {
        int size = this.datagram.Length;

        while (!data.IsEmpty)
        {
            if (this.buffered == 0 && data.Length >= size)
            {
                this.socket.SendTo(data[..size], SocketFlags.None, this.destination);
                data = data[size..];
                continue;
            }

            data = data[this.Fill(data)..];

            if (this.buffered < size) continue;

            this.socket.SendTo(this.datagram, SocketFlags.None, this.destination);
            this.buffered = 0;
        }
    }

    private int Fill(ReadOnlySpan<byte> data)
    {
        int count = Math.Min(data.Length, this.datagram.Length - this.buffered);
        data[..count].CopyTo(this.datagram.AsSpan(this.buffered));
        this.buffered += count;
        return count;
    }

    private static void Configure(Socket socket, IPAddress address, UdpOutputOptions options)
    {
        IPAddress? local = string.IsNullOrWhiteSpace(options.LocalAddress)
            ? null
            : IPAddress.Parse(options.LocalAddress);

        if (local is not null) socket.Bind(new IPEndPoint(local, 0));

        bool ipv6 = address.AddressFamily == AddressFamily.InterNetworkV6;
        bool multicast = ipv6
            ? address.IsIPv6Multicast
            : (address.GetAddressBytes()[0] & 0xF0) == 0xE0;
        if (!multicast)
        {
            socket.Ttl = (short)Math.Max(1, options.TimeToLive);
            return;
        }

        SocketOptionLevel level = ipv6
            ? SocketOptionLevel.IPv6
            : SocketOptionLevel.IP;

        socket.SetSocketOption(level, SocketOptionName.MulticastTimeToLive, options.TimeToLive);
        socket.SetSocketOption(level, SocketOptionName.MulticastLoopback, options.MulticastLoopback);

        if (local is null) return;

        if (ipv6)
            socket.SetSocketOption(level, SocketOptionName.MulticastInterface, InterfaceIndex(local));
        else
            socket.SetSocketOption(level, SocketOptionName.MulticastInterface, local.GetAddressBytes());
    }

    private static int InterfaceIndex(IPAddress local)
    {
        if (local.ScopeId != 0) return (int)local.ScopeId;

        byte[] bytes = local.GetAddressBytes();
        NetworkInterface? nic = NetworkInterface.GetAllNetworkInterfaces()
            .FirstOrDefault(candidate => candidate.GetIPProperties().UnicastAddresses.Any(Matches));

        return nic?.GetIPProperties().GetIPv6Properties().Index ??
               throw new InvalidOperationException($"No network interface has the address {local}.");

        bool Matches(UnicastIPAddressInformation unicast) => unicast.Address.GetAddressBytes().AsSpan().SequenceEqual(bytes);
    }
}
