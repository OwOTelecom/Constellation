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

using System.Diagnostics;
using System.Threading.Channels;
using Constellation.Server.Video.Feeds;

namespace Constellation.Server.Video.Pipeline;

/// <summary>
///     Sends transport stream chunks to all subscribed receivers.
/// </summary>
/// <param name="feed">The feed whose settings apply.</param>
/// <param name="logger">The logger of the feed.</param>
public sealed class TransportStreamBroadcaster(FeedContext feed, ILogger logger)
{
    private readonly Lock @lock = new();

    private bool completed;
    private Subscriber[] subscribers = [];

    /// <summary>
    ///     The distinct connections that are currently subscribed.
    /// </summary>
    public IReadOnlyList<string> ConnectionIds =>
    [
        .. Volatile.Read(ref this.subscribers).Select(subscriber => subscriber.ConnectionId).Distinct(),
    ];

    /// <summary>
    ///     Ends all subscriptions and any made later.
    /// </summary>
    public void Complete()
    {
        Subscriber[] ended;
        lock (this.@lock)
        {
            (ended, this.subscribers, this.completed) = (this.subscribers, [], true);
        }

        foreach (Subscriber subscriber in ended) subscriber.Channel.Writer.TryComplete();
    }

    /// <summary>
    ///     Queues a chunk for every subscriber without waiting.
    /// </summary>
    /// <param name="chunk">The transport stream packets to send.</param>
    public void Publish(byte[] chunk)
    {
        foreach (Subscriber subscriber in Volatile.Read(ref this.subscribers))
            subscriber.Channel.Writer.TryWrite(chunk);
    }

    /// <summary>
    ///     Subscribes a connection to the stream.
    /// </summary>
    /// <param name="connectionId">The connection of the receiver.</param>
    /// <param name="cancellationToken">Ends the subscription.</param>
    /// <returns>The reader for the chunks.</returns>
    /// <remarks>The oldest chunks are dropped when a receiver falls behind.</remarks>
    public ChannelReader<byte[]> Subscribe(string connectionId, CancellationToken cancellationToken)
    {
        long dropped = 0;
        long logged = 0;
        BoundedChannelOptions bounds = new(feed.Settings.ReceiverBufferChunks)
        {
            FullMode     = BoundedChannelFullMode.DropOldest,
            SingleWriter = true,
            SingleReader = true,
        };
        Subscriber subscriber = new(connectionId, Channel.CreateBounded<byte[]>(bounds, _ =>
        {
            dropped++;
            if (Stopwatch.GetElapsedTime(logged) < TimeSpan.FromSeconds(5)) return;

            logger.Warning("Receiver {ConnectionId} is falling behind, dropped {Chunks} chunks", connectionId, dropped);
            dropped = 0;
            logged  = Stopwatch.GetTimestamp();
        }));

        lock (this.@lock)
        {
            if (!this.completed) this.subscribers = [.. this.subscribers, subscriber];
            else subscriber.Channel.Writer.TryComplete();
        }

        cancellationToken.Register(() =>
        {
            lock (this.@lock)
            {
                this.subscribers = [.. this.subscribers.Where(other => other != subscriber)];
            }

            subscriber.Channel.Writer.TryComplete();
        });

        return subscriber.Channel.Reader;
    }

    private sealed record Subscriber(string ConnectionId, Channel<byte[]> Channel);
}
