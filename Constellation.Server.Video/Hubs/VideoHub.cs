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

using System.Threading.Channels;
using Constellation.Core.Database.Entities;
using Constellation.Core.Shared;
using Constellation.Server.Video.Feeds;
using JetBrains.Annotations;
using Microsoft.AspNetCore.SignalR;

namespace Constellation.Server.Video.Hubs;

/// <summary>
///     Streams feed video to receivers.
/// </summary>
/// <param name="feeds">The running feeds.</param>
/// <param name="connections">Tracks the connected receivers.</param>
public sealed class VideoHub
(
    FeedManager feeds,
    StarConnections connections
) : Hub
{
    private static readonly ILogger Log = Serilog.Log.ForContext<VideoHub>();

    /// <inheritdoc />
    public override async Task OnConnectedAsync()
    {
        Guid starId = Guid.Parse(this.Context.UserIdentifier!);
        if (await connections.GetStarAsync(starId, this.Context.ConnectionAborted) is { } star)
            connections.Track(this.Context.ConnectionId, star, this.Context.Abort);
        else
            this.Context.Abort();
        await base.OnConnectedAsync();
    }

    /// <inheritdoc />
    public override Task OnDisconnectedAsync(Exception? exception)
    {
        connections.Remove(this.Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    ///     Subscribes the calling receiver to the video of its feed.
    /// </summary>
    /// <param name="cancellationToken">Ends the subscription.</param>
    /// <returns>The transport stream chunks. The stream ends at once when the Star has no running feed.</returns>
    /// <exception cref="HubException">The Star of the connection is no longer known.</exception>
    [UsedImplicitly]
    [HubMethodName(VideoHubMethods.Subscribe)]
    public ChannelReader<byte[]> Subscribe(CancellationToken cancellationToken)
    {
        string connectionId = this.Context.ConnectionId;
        Star star = connections.Find(connectionId) ?? throw new HubException("This Star no longer exists.");
        if (feeds.Find(star.FeedId) is not { } feed)
        {
            Log.Warning("Star {Star} asked for video but is not assigned to a running feed", star.Name);
            Channel<byte[]> none = Channel.CreateBounded<byte[]>(1);
            none.Writer.Complete();
            return none.Reader;
        }

        Log.Information("Star {StarId} subscribed as receiver {ConnectionId}", star.Id, connectionId);
        cancellationToken.Register(() =>
            Log.Information("Receiver {ConnectionId} of Star {StarId} unsubscribed", connectionId, star.Id));

        ChannelReader<byte[]> reader = feed.Broadcaster.Subscribe(connectionId, cancellationToken);
        _ = feed.Runner.OnReceiverSubscribedAsync(connectionId, cancellationToken);

        return reader;
    }
}
