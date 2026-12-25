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

using System.Security.Cryptography;
using Constellation.Core.Database.Entities;
using Constellation.Core.Shared;
using Constellation.Server.Video.Exec;
using Constellation.Server.Video.Feeds;
using Constellation.Server.Video.Pipeline;

namespace Constellation.Server.Video.Workflows;

/// <summary>
///     Runs the workflows of a feed.
/// </summary>
/// <param name="feed">The feed the workflows belong to.</param>
/// <param name="broadcaster">Provides the subscribed receivers.</param>
/// <param name="dispatcher">Sends commands to the receivers.</param>
/// <param name="logger">The logger of the feed.</param>
/// <param name="stop">Cancels all workflows when the feed stops.</param>
public sealed class WorkflowRunner
(
    FeedContext feed,
    TransportStreamBroadcaster broadcaster,
    ExecDispatcher dispatcher,
    ILogger logger,
    CancellationToken stop
)
{
    private volatile bool cued;
    private volatile int cueWindow;
    private DateTime? opened;
    private volatile Guid[] preloaded = [];
    private volatile string presentationId = NewPresentationId();

    /// <summary>
    ///     Whether a cue was detected in the current window.
    /// </summary>
    public bool Cued => this.cued;

    /// <summary>
    ///     Closes the cue window. Does nothing when none is open.
    /// </summary>
    /// <param name="detected">
    ///     Whether the cue was detected. Otherwise the missed cue workflows run and preloaded presentations are
    ///     cancelled.
    /// </param>
    /// <returns>A task that completes when the window is closed.</returns>
    public async Task CloseCueWindowAsync(bool detected)
    {
        if (this.opened is null) return;

        (this.opened, this.cued)    = (null, false);
        (int window, Guid[] loaded) = (this.cueWindow, Interlocked.Exchange(ref this.preloaded, []));
        if (!detected)
            await Task.WhenAll(this.RunAllAsync(WorkflowTrigger.CueMissed, Scope.All, stop),
                this.PresentAllAsync(this.CuePlays().Where(play => loaded.Contains(play.Step.Id)), PresentationAction.Cancel));
        feed.CloseCue(window);
    }

    /// <summary>
    ///     Runs the cue workflows, timed from the detected cue.
    /// </summary>
    /// <param name="pts">The video PTS of the cue.</param>
    /// <param name="frame">The index of the first cue frame.</param>
    /// <param name="sinceCue">The time that has passed since the cue.</param>
    /// <returns>A task that completes when the workflows have finished.</returns>
    public Task CueAsync(long pts, long frame, TimeSpan sinceCue)
    {
        this.cued    = true;
        feed.LastCue = DateTimeOffset.UtcNow;
        return this.RunAllAsync(WorkflowTrigger.CueDetect, new Scope(null, pts, sinceCue, frame)
        {
            Preloaded = this.preloaded,
        }, stop);
    }

    /// <summary>
    ///     Runs the subscription workflows for a new receiver.
    /// </summary>
    /// <param name="connectionId">The connection of the receiver.</param>
    /// <param name="subscription">Cancels the workflows when the receiver unsubscribes.</param>
    /// <returns>A task that completes when the workflows have finished.</returns>
    public async Task OnReceiverSubscribedAsync(string connectionId, CancellationToken subscription)
    {
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(subscription, stop);
        await this.RunAllAsync(WorkflowTrigger.Subscribed, new Scope(connectionId), linked.Token);
    }

    /// <summary>
    ///     Opens a cue window, runs its workflows and preloads the cue presentations.
    /// </summary>
    /// <param name="start">The start of the window. Ignored when this window is already open.</param>
    /// <returns>A task that completes when the workflows and preloads have finished.</returns>
    /// <remarks>A window that is still open is closed first.</remarks>
    public Task OpenCueWindowAsync(DateTime start)
    {
        if (this.opened == start) return Task.CompletedTask;

        Task closed = this.CloseCueWindowAsync(this.cued);
        this.opened = start;
        (string Workflow, WorkflowStep Step)[] plays = [.. this.CuePlays()];
        (this.presentationId, this.cueWindow, this.preloaded) =
            (NewPresentationId(), feed.OpenCue(), [.. plays.Select(play => play.Step.Id)]);
        return Task.WhenAll(closed, this.RunAllAsync(WorkflowTrigger.CueWindow, Scope.All, stop),
            this.PresentAllAsync(plays, PresentationAction.Load));
    }

    /// <summary>
    ///     Runs a workflow for all subscribed receivers.
    /// </summary>
    /// <param name="workflow">The workflow to run.</param>
    /// <returns>
    ///     <see langword="true" /> when all steps ran, or <see langword="false" /> when the workflow failed or was
    ///     cancelled.
    /// </returns>
    /// <remarks>Commands that fail on a receiver do not fail the workflow.</remarks>
    public Task<bool> RunAsync(FeedWorkflow workflow) => this.RunAsync(workflow, Scope.All, stop);

    private async Task ApplyAtAsync(WorkflowStep step, Scope scope, TimeSpan at, CancellationToken cancellationToken)
    {
        bool overlay = step.Kind == WorkflowStepKind.Overlay;
        TimeSpan delay = at -
                         scope.SinceCue -
                         (overlay
                             ? TimeSpan.FromSeconds(3)
                             : TimeSpan.Zero);
        if (delay > TimeSpan.Zero) await Task.Delay(delay, cancellationToken);
        if (overlay)
            await feed.SetOverlayAsync(scope.Overlay(step), step.Transition, step.Duration, scope.Frame, at);
        else
            feed.SetVariable(step.Variable!, step.Value, step.NextCueOnly);
    }

    private IEnumerable<(string Workflow, WorkflowStep Step)> CuePlays() => feed.Workflows(WorkflowTrigger.CueDetect)
        .SelectMany(workflow => workflow.Steps
            .Where(step => step is { Kind: WorkflowStepKind.Presentation, Action: PresentationAction.Play })
            .Select(step => (workflow.Name, step)));

    private async Task<Scope> FollowOverlayAsync(Run run, WorkflowStep step, Scope scope)
    {
        if (await feed.SetOverlayAsync(scope.Overlay(step), step.Transition, step.Duration) is not var (frame, pts))
            return scope;

        logger.Debug("Workflow {Workflow} follows the overlay switch at frame {Frame} (PTS {Pts})", run.Workflow, frame, pts);
        return scope with
        {
            Cue = pts,
            Frame = frame,
        };
    }

    private Task PresentAllAsync(IEnumerable<(string Workflow, WorkflowStep Step)> plays, PresentationAction action) =>
        Task.WhenAll(plays.Select(play => this.PresentAsync(new Run(play.Workflow, stop), Scope.All, play.Step, null, action)));

    private Task PresentAsync(Run run, Scope scope, WorkflowStep step, TimeSpan? at, PresentationAction action)
    {
        string id = feed.Resolve(step.Presentation ?? $"{{{FeedState.PresentationId}}}", this.presentationId);
        string start = at is null
            ? ""
            : ",StartTime={StartTime}";
        string load =
            $"File={{0}},Flavor={step.Flavor},Duration={Math.Round(step.Duration.TotalSeconds * 30)},PresentationId={id}" +
            $"{(step.Options is { } options ? $",{options}" : "")}";
        string runPres = $"runPres(File={{0}},PresentationId={id}{start})";
        TimeSpan? settled = run.Touched.TryGetValue(id, out TimeSpan last)
            ? last + TimeSpan.FromSeconds(1)
            : null;
        if (at is { } touched && action != PresentationAction.Load) run.Touched[id] = touched;

        if (action == PresentationAction.Play && scope.Preloaded.Contains(step.Id)) action = PresentationAction.Run;
        if (action != PresentationAction.Play || at is not { } time)
            return action switch
            {
                PresentationAction.Cancel => this.SendAsync(run, scope, step,
                    $"cancelPres(File={{0}},PresentationId={id}{start})", at),
                PresentationAction.Load => this.SendAsync(run, scope, step, $"loadPres({load})", at, loads: id),
                PresentationAction.Run => this.SendAsync(run, scope, step, runPres, at, id),
                _ => this.SendAsync(run, scope, step, $"loadRunPres({load})", null),
            };

        TimeSpan loadAt = time - TimeSpan.FromSeconds(10);
        if (settled > loadAt)
            loadAt = settled < time
                ? settled.Value
                : time;
        return Task.WhenAll(this.SendAsync(run, scope, step, $"loadPres({load})", loadAt > scope.SinceCue
                ? loadAt
                : null, loads: id),
            this.SendAsync(run, scope, step, runPres, at, id));
    }

    private Task<bool[]> RunAllAsync(WorkflowTrigger trigger, Scope scope, CancellationToken cancellationToken) =>
        Task.WhenAll(feed.Workflows(trigger).Select(workflow => this.RunAsync(workflow, scope, cancellationToken)));

    private async Task<bool> RunAsync(FeedWorkflow workflow, Scope scope, CancellationToken cancellationToken)
    {
        logger.Information("Running workflow {Workflow} ({Trigger})", workflow.Name, workflow.Trigger);
        try
        {
            await this.RunStepsAsync(new Run(workflow.Name, cancellationToken), workflow, scope);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return false;
        }
        catch (Exception exception)
        {
            logger.Error(exception, "Workflow {Workflow} failed", workflow.Name);
            return false;
        }
    }

    private async Task<Scope> RunStepAsync(Run run, WorkflowStep step, Scope scope, List<Task> pending)
    {
        switch (step.Kind)
        {
            case WorkflowStepKind.Overlay:
                return await this.FollowOverlayAsync(run, step, scope);
            case WorkflowStepKind.Wait:
                await Task.Delay(step.Duration, run.Token);
                break;
            case WorkflowStepKind.Variable:
                feed.SetVariable(step.Variable!, step.Value, step.NextCueOnly);
                break;
            case WorkflowStepKind.Command:
                pending.Add(this.SendAsync(run, scope, step, step.Command!, null));
                break;
            case WorkflowStepKind.Presentation:
                pending.Add(this.PresentAsync(run, scope, step, null, step.Action));
                if (step.WaitForEnd) await Task.Delay(step.Duration, run.Token);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(step), step.Kind, "Unknown step kind.");
        }

        return scope;
    }

    private async Task RunStepsAsync(Run run, FeedWorkflow workflow, Scope scope)
    {
        List<Task> pending = [];
        TimeSpan clock = TimeSpan.Zero;
        scope = scope with
        {
            Previous = feed.Overlay,
        };
        foreach (WorkflowStep step in workflow.Steps)
        {
            if (scope.Cue is null)
            {
                scope = await this.RunStepAsync(run, step, scope, pending);
                continue;
            }

            TimeSpan at = clock + step.Offset;
            pending.Add(step.Kind switch
            {
                WorkflowStepKind.Wait => Task.CompletedTask,
                WorkflowStepKind.Command => this.SendAsync(run, scope, step, step.Command!, at),
                WorkflowStepKind.Presentation => this.PresentAsync(run, scope, step, at, step.Action),
                _ => this.ApplyAtAsync(step, scope, at, run.Token),
            });
            clock = step switch
            {
                { Kind: WorkflowStepKind.Wait } => clock + step.Duration,
                { WaitForEnd: true } => at + step.Duration,
                _ => clock,
            };
        }

        await Task.WhenAll(pending);
    }

    private Task SendAsync
    (
        Run run,
        Scope scope,
        WorkflowStep step,
        string command,
        TimeSpan? at,
        string? after = null,
        string? loads = null
    )
    {
        IReadOnlyList<string> connectionIds = scope.ConnectionId is { } connection
            ? [connection]
            : broadcaster.ConnectionIds;
        if (connectionIds.Count == 0)
        {
            logger.Information("Skipping commands of workflow {Workflow}: no receivers are subscribed", run.Workflow);
            return Task.CompletedTask;
        }

        string resolved = feed.Resolve(command, this.presentationId);
        TimeSpan paced = feed.Settings.Pacing is { Enabled: true } pacing
            ? pacing.Delay
            : TimeSpan.Zero;
        (long? pts, TimeSpan wait) = (scope.Cue, at) is ({ } cue, { } offset)
            ? ((long?)CuePts(cue, offset), TimeSpan.FromTicks(Math.Max(0, offset.Ticks)) + paced)
            : (null, TimeSpan.Zero);

        return Task.WhenAll(connectionIds.Select(connectionId =>
        {
            Task<bool> task = SendToAsync(connectionId, after is null
                ? null
                : run.Loads.GetValueOrDefault((connectionId, after)));
            if (loads is not null) run.Loads[(connectionId, loads)] = task;
            return task;
        }));

        async Task<bool> SendToAsync(string connectionId, Task<bool>? load)
        {
            if (load is null || await load)
                return await dispatcher.SendAsync(connectionId, run.Workflow, step, resolved, pts, wait, run.Token);

            logger.Warning("Skipping {Command} of workflow {Workflow} on receiver {ConnectionId}: the presentation did not load",
                resolved, run.Workflow, connectionId);
            return false;
        }
    }

    private static long CuePts(long pts, TimeSpan offset)
    {
        long shifted = pts + (long)Math.Round(offset.TotalSeconds * TransportStream.PtsClockHz);
        return (shifted % TransportStream.PtsModulus + TransportStream.PtsModulus) % TransportStream.PtsModulus;
    }

    private static string NewPresentationId() => RandomNumberGenerator.GetHexString(16);

    private sealed record Run(string Workflow, CancellationToken Token)
    {
        public Dictionary<(string Connection, string Presentation), Task<bool>> Loads { get; } = [];

        public Dictionary<string, TimeSpan> Touched { get; } = [];
    }

    private sealed record Scope(string? ConnectionId, long? Cue = null, TimeSpan SinceCue = default, long? Frame = null)
    {
        public static readonly Scope All = new(ConnectionId: null);

        public Guid[] Preloaded { get; init; } = [];

        public string? Previous { get; init; }

        public string? Overlay(WorkflowStep step) => step.Overlay == WorkflowStep.PreviousOverlay
            ? this.Previous
            : step.Overlay;
    }
}
