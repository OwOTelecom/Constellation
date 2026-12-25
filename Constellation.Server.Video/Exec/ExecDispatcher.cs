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

using Constellation.Core.Database.Entities;
using Constellation.Core.Shared;
using Constellation.Core.Shared.Configuration;
using Constellation.Server.Video.Feeds;
using Constellation.Server.Video.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace Constellation.Server.Video.Exec;

/// <summary>
///     Sends exec commands to the receivers of a feed.
/// </summary>
/// <param name="feed">The feed whose settings apply.</param>
/// <param name="hubContext">The hub the receivers are connected to.</param>
/// <param name="connections">The connected receivers.</param>
/// <param name="logger">The logger of the feed.</param>
public sealed class ExecDispatcher
(
    FeedContext feed,
    IHubContext<VideoHub> hubContext,
    StarConnections connections,
    ILogger logger
)
{
    /// <summary>
    ///     Sends a signed command to a receiver and waits for its result.
    /// </summary>
    /// <param name="connectionId">The connection of the receiver.</param>
    /// <param name="workflow">The workflow name to log.</param>
    /// <param name="step">The step that sends the command. It decides which Stars are targeted.</param>
    /// <param name="command">The command to run.</param>
    /// <param name="pts">The video PTS to run the command at, or <see langword="null" /> when it is not timed.</param>
    /// <param name="wait">The time to allow on top of the configured exec timeout.</param>
    /// <param name="cancellationToken">Cancels the command.</param>
    /// <returns>
    ///     Whether the command succeeded. Also <see langword="true" /> when the receiver is gone or not targeted.
    /// </returns>
    /// <remarks>Failures are logged and not thrown.</remarks>
    public async Task<bool> SendAsync
    (
        string connectionId,
        string workflow,
        WorkflowStep step,
        string command,
        long? pts,
        TimeSpan wait,
        CancellationToken cancellationToken
    )
    {
        if (connections.Find(connectionId) is not { } star || !step.Targets(star.Id)) return true;

        FeedSettings current = feed.Settings;
        TimeSpan timeout = current.ExecTimeout + wait;
        using CancellationTokenSource timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);

        logger.Information("Sending exec {Command} for workflow {Workflow} to receiver {ConnectionId}", command, workflow,
            connectionId);
        ExecResult? result = null;
        try
        {
            result = await hubContext.Clients.Client(connectionId)
                .InvokeAsync<ExecResult?>(VideoHubMethods.Exec,
                    HubAuth.SignExec(star.Key, command, DateTimeOffset.UtcNow, pts),
                    timeoutSource.Token);

            if (result is null)
                logger.Warning("Receiver {ConnectionId} returned no exec result for workflow {Workflow}", connectionId,
                    workflow);
            else if (result.Success)
                logger.Information("Receiver {ConnectionId} ran exec {Command} for workflow {Workflow} (exit code {ExitCode})",
                    connectionId, result.Command ?? command, workflow, result.ExitCode);
            else
                logger.Warning(
                    "Exec {Command} for workflow {Workflow} failed on receiver {ConnectionId} (exit code {ExitCode}): {Error}",
                    result.Command ?? command, workflow, connectionId, result.ExitCode, result.Error ?? result.StandardError);

            if (!string.IsNullOrEmpty(result?.StandardOutput))
                logger.Debug("Exec output for workflow {Workflow} from receiver {ConnectionId}: {Output}", workflow,
                    connectionId, result.StandardOutput);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        { }
        catch (OperationCanceledException)
        {
            logger.Warning("Receiver {ConnectionId} did not report the exec result for workflow {Workflow} within {Timeout}",
                connectionId, workflow, timeout);
        }
        catch (Exception exception)
        {
            logger.Error(exception, "Could not send exec for workflow {Workflow} to receiver {ConnectionId}", workflow,
                connectionId);
        }
        finally
        {
            DiscordWebhook.Post(current.DiscordWebhook, star.WebhookLabel, result?.Command ?? command);
        }

        return result?.Success ?? false;
    }
}
