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

using Constellation.Core.Shared;
using Microsoft.AspNetCore.SignalR;

namespace Constellation.Server.SCMT.Hubs;

/// <summary>
///     The SignalR hub that Star receivers connect to.
/// </summary>
/// <param name="link">The link that tracks connected Stars.</param>
public sealed class StarHub(StarLink link) : Hub
{
    private Guid StarId => StarAuthMiddleware.StarId(this.Context.User!);

    /// <summary>
    ///     Records the result of a file transfer reported by the receiver.
    /// </summary>
    /// <param name="result">The transfer result.</param>
    [HubMethodName(StarHubMethods.CompleteTransfer)]
    public void CompleteTransfer(TransferResult result) => link.CompleteTransfer(this.StarId, result);

    /// <inheritdoc />
    public override Task OnConnectedAsync()
    {
        link.Connect(this.StarId, this.Context.ConnectionId, this.Context.Abort);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public override Task OnDisconnectedAsync(Exception? exception)
    {
        link.Disconnect(this.StarId, this.Context.ConnectionId);
        return Task.CompletedTask;
    }

    /// <summary>
    ///     Records the status reported by the receiver.
    /// </summary>
    /// <param name="status">The reported status.</param>
    [HubMethodName(StarHubMethods.ReportStatus)]
    public void ReportStatus(StarStatus status) => link.Report(this.StarId, this.Context.ConnectionId, status);
}
