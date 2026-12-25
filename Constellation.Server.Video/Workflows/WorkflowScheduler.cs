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
using Constellation.Server.Video.Feeds;

namespace Constellation.Server.Video.Workflows;

/// <summary>
///     Runs the scheduled workflows of a feed at their local times.
/// </summary>
/// <param name="feed">The feed the workflows belong to.</param>
/// <param name="runner">Runs the workflows.</param>
/// <param name="logger">The logger of the feed.</param>
public sealed class WorkflowScheduler(FeedContext feed, WorkflowRunner runner, ILogger logger)
{
    private static readonly TimeSpan MaxWait = TimeSpan.FromMinutes(1);

    /// <summary>
    ///     Schedules the workflows and reschedules them when they change.
    /// </summary>
    /// <param name="stoppingToken">Stops the scheduling.</param>
    /// <returns>A task that completes when the scheduler has stopped.</returns>
    public async Task RunAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            TaskCompletionSource changed = new(TaskCreationOptions.RunContinuationsAsynchronously);
            Action onChanged = () => changed.TrySetResult();
            feed.WorkflowsChanged += onChanged;
            using CancellationTokenSource reload = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            CancellationToken token = reload.Token;
            Task[] runs =
            [
                .. feed.Workflows(WorkflowTrigger.Schedule)
                    .Select(workflow => this.RunScheduleAsync(workflow, token)),
            ];

            await changed.Task.WaitAsync(stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            feed.WorkflowsChanged -= onChanged;
            await reload.CancelAsync();
            await Task.WhenAll(runs);

            if (!stoppingToken.IsCancellationRequested) logger.Information("Workflows changed, rescheduling");
        }
    }

    private async Task RunScheduleAsync(FeedWorkflow workflow, CancellationToken reload)
    {
        DateTime last = DateTime.MinValue;

        try
        {
            while (true)
            {
                DateTime now = DateTime.Now;
                DateTime after = now > last
                    ? now
                    : last;
                DateTime next = NextOccurrence(workflow, after);
                logger.Information("Workflow {Workflow} scheduled for {Next}", workflow.Name, next);

                if (!await WaitUntilAsync(next, reload)) return;

                last = next;
                _    = runner.RunAsync(workflow);
            }
        }
        catch (Exception exception)
        {
            logger.Error(exception, "Could not schedule workflow {Workflow}, it will not run until the workflows change",
                workflow.Name);
        }
    }

    private static DateTime NextOccurrence(FeedWorkflow workflow, DateTime after)
    {
        long every = (workflow.Every ?? TimeSpan.FromDays(1)).Ticks;
        DateTime anchor = after.Date + workflow.At, tomorrow = after.Date.AddDays(1);

        long intervals = (long)Math.Floor((double)(after - anchor).Ticks / every) + 1;
        DateTime next = anchor.AddTicks(intervals * every);
        return next < tomorrow
            ? next
            : tomorrow.AddTicks(workflow.At.Ticks % every);
    }

    private static async Task<bool> WaitUntilAsync(DateTime until, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            TimeSpan remaining = until - DateTime.Now;
            if (remaining <= TimeSpan.Zero) return true;

            TimeSpan wait = remaining < MaxWait
                ? remaining
                : MaxWait;
            await Task.Delay(wait, cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        return false;
    }
}
