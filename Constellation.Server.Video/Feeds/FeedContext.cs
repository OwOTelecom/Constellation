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

using System.Collections.Frozen;
using Constellation.Core.Database.Entities;
using Constellation.Core.Shared.Configuration;
using Constellation.Server.Video.Pipeline;
using Constellation.Server.Video.Workflows;

namespace Constellation.Server.Video.Feeds;

/// <summary>
///     The shared settings, automation and state of a running feed.
/// </summary>
/// <param name="id">The ID of the feed.</param>
/// <param name="name">The name of the feed.</param>
/// <param name="settings">The initial settings.</param>
/// <param name="state">The saved overlay and variable state.</param>
public sealed class FeedContext(Guid id, string name, FeedSettings settings, FeedState state)
{
    private readonly Lock gate = new();

    private volatile FeedAutomation automation = FeedAutomation.Empty;
    private volatile Compositor? compositor;
    private int cueWindow;
    private CancellationTokenSource restart = new();
    private volatile FeedSettings settings = settings;
    private bool stateChanged;

    /// <summary>
    ///     The name of the feed.
    /// </summary>
    public string Name { get; private set; } = name;

    /// <summary>
    ///     Whether FFmpeg is running for the feed.
    /// </summary>
    public bool Running { get; set; }

    /// <summary>
    ///     The latest pipeline status or error, or <see langword="null" /> before the pipeline starts.
    /// </summary>
    public string? Status { get; set; }

    /// <summary>
    ///     The time of the last detected cue, or <see langword="null" /> when there was none.
    /// </summary>
    public DateTimeOffset? LastCue { get; set; }

    /// <summary>
    ///     The current workflows, variables and overlays.
    /// </summary>
    public FeedAutomation Automation => this.automation;

    /// <summary>
    ///     The ID of the feed.
    /// </summary>
    public Guid Id => id;

    /// <summary>
    ///     The name of the selected overlay, or <see langword="null" /> when none is selected.
    /// </summary>
    public string? Overlay => state.Overlay;

    /// <summary>
    ///     A token that is cancelled at the next pipeline restart.
    /// </summary>
    public CancellationToken RestartToken => Volatile.Read(ref this.restart).Token;

    /// <summary>
    ///     The current settings.
    /// </summary>
    public FeedSettings Settings => this.settings;

    /// <summary>
    ///     Occurs after the automation was replaced.
    /// </summary>
    public event Action? WorkflowsChanged;

    /// <summary>
    ///     Sets the compositor that shows overlay changes.
    /// </summary>
    /// <param name="attached">The running compositor, or <see langword="null" /> to detach it.</param>
    /// <param name="source">
    ///     The automation the compositor was built from. The overlay is refreshed when it is outdated.
    /// </param>
    public void AttachCompositor(Compositor? attached, FeedAutomation? source = null)
    {
        this.compositor = attached;
        if (source is not null && !ReferenceEquals(source, this.automation)) _ = this.ShowOverlayAsync();
    }

    /// <summary>
    ///     Clears the variables of a cue window.
    /// </summary>
    /// <param name="window">The number from <see cref="OpenCue" />. Ignored when a newer window is open.</param>
    public void CloseCue(int window) => this.Change(() =>
    {
        if (window == this.cueWindow) state.Cue = [];
    });

    /// <summary>
    ///     Determines whether the pipeline needs a compositor.
    /// </summary>
    /// <param name="source">The automation to check.</param>
    /// <returns><see langword="true" /> when an overlay is active or an enabled workflow can change it.</returns>
    public bool Composited(FeedAutomation source) => this.OverlayIn(source) is not null ||
                                                     source.Workflows.Any(workflow =>
                                                         workflow.Enabled &&
                                                         workflow.Steps.Any(step => step.Kind == WorkflowStepKind.Overlay));

    /// <summary>
    ///     Opens a cue window and applies the variables set for the next cue.
    /// </summary>
    /// <returns>The number of the window, to pass to <see cref="CloseCue" />.</returns>
    public int OpenCue()
    {
        lock (this.gate)
        {
            (state.Cue, state.NextCue, this.stateChanged) = (state.NextCue, [], true);
            return ++this.cueWindow;
        }
    }

    /// <summary>
    ///     Finds the overlay to show from the given automation.
    /// </summary>
    /// <param name="source">The automation that provides the overlays.</param>
    /// <returns>
    ///     The selected overlay, or the configured default when it is unavailable. <see langword="null" /> without
    ///     either.
    /// </returns>
    public (string Name, string Path)? OverlayIn(FeedAutomation source) => new[]
    {
        state.Overlay, this.settings.Video.Overlay.Image,
    }.FirstOrDefault(overlay => overlay is not null && source.Overlays.ContainsKey(overlay)) is { } active
        ? (active, source.Overlays[active])
        : null;

    /// <summary>
    ///     Replaces the variable placeholders in a command.
    /// </summary>
    /// <param name="command">The command to resolve.</param>
    /// <param name="presentationId">The value of the presentation ID placeholder.</param>
    /// <returns>The resolved command. Unknown placeholders are kept.</returns>
    public string Resolve(string command, string presentationId)
    {
        lock (this.gate)
        {
            return state.Resolve(command, this.automation.Variables, presentationId);
        }
    }

    /// <summary>
    ///     Restarts the pipeline by cancelling <see cref="RestartToken" />.
    /// </summary>
    public void Restart() => Interlocked.Exchange(ref this.restart, new CancellationTokenSource()).Cancel();

    /// <summary>
    ///     Marks the state as unsaved again after a failed save.
    /// </summary>
    public void RestoreState()
    {
        lock (this.gate)
        {
            this.stateChanged = true;
        }
    }

    /// <summary>
    ///     Replaces the automation and refreshes the overlay.
    /// </summary>
    /// <param name="newAutomation">The new automation.</param>
    public void SetAutomation(FeedAutomation newAutomation)
    {
        this.automation = newAutomation;
        _               = this.ShowOverlayAsync();
        this.WorkflowsChanged?.Invoke();
    }

    /// <summary>
    ///     Selects an overlay and shows it.
    /// </summary>
    /// <param name="overlay">The name of the overlay, or <see langword="null" /> to use the configured default.</param>
    /// <param name="transition">The transition to use.</param>
    /// <param name="duration">The length of the transition.</param>
    /// <param name="anchor">
    ///     The frame that <paramref name="offset" /> counts from, or <see langword="null" /> to switch as soon as
    ///     possible.
    /// </param>
    /// <param name="offset">The time from the anchor to the switch.</param>
    /// <returns>
    ///     The frame and PTS of the switch, or <see langword="null" /> when it was not made live or its PTS is unknown.
    /// </returns>
    /// <remarks>The pipeline restarts when an overlay cannot be switched live.</remarks>
    public Task<(long Frame, long Pts)?> SetOverlayAsync
        (string? overlay, OverlayTransition transition, TimeSpan duration, long? anchor = null, TimeSpan offset = default)
    {
        this.Change(() => state.Overlay = overlay);
        return this.ShowOverlayAsync(transition, duration, anchor, offset);
    }

    /// <summary>
    ///     Sets or clears a variable.
    /// </summary>
    /// <param name="variable">The name of the variable.</param>
    /// <param name="value">The new value, or <see langword="null" /> to return to the default.</param>
    /// <param name="nextCueOnly">Whether the value only applies to the next cue window. Ignored when clearing.</param>
    public void SetVariable(string variable, string? value, bool nextCueOnly) => this.Change(() =>
    {
        if (value is not null && nextCueOnly)
        {
            state.NextCue[variable] = value;
            return;
        }

        if (value is null)
            state.Values.Remove(variable);
        else
            state.Values[variable] = value;
        state.NextCue.Remove(variable);
    });

    /// <summary>
    ///     Takes the state for saving when it has changed.
    /// </summary>
    /// <returns>The state as JSON, or <see langword="null" /> when nothing changed since the last call.</returns>
    public string? TakeState()
    {
        lock (this.gate)
        {
            if (!this.stateChanged) return null;

            this.stateChanged = false;
            return state.ToJson();
        }
    }

    /// <summary>
    ///     Applies a new name and settings, then restarts the pipeline.
    /// </summary>
    /// <param name="newName">The new name.</param>
    /// <param name="newSettings">The new settings.</param>
    public void Update(string newName, FeedSettings newSettings)
    {
        (this.Name, this.settings) = (newName, newSettings);
        this.Restart();
    }

    /// <summary>
    ///     Gets the enabled workflows with a trigger.
    /// </summary>
    /// <param name="trigger">The trigger to match.</param>
    /// <returns>The matching workflows.</returns>
    public IEnumerable<FeedWorkflow> Workflows(WorkflowTrigger trigger) =>
        this.automation.Workflows.Where(workflow => workflow.Enabled && workflow.Trigger == trigger);

    private void Change(Action change)
    {
        lock (this.gate)
        {
            change();
            this.stateChanged = true;
        }
    }

    private async Task<(long Frame, long Pts)?> ShowOverlayAsync
    (
        OverlayTransition transition = OverlayTransition.Cut,
        TimeSpan duration = default,
        long? anchor = null,
        TimeSpan offset = default
    )
    {
        FeedAutomation source = this.automation;
        if (this.compositor is not { } current)
        {
            if (this.Composited(source)) this.Restart();
            return null;
        }

        if (await current.SwitchAsync(this.OverlayIn(source), transition, duration, anchor, offset) is { } frame)
            return current.Pts(frame) is { } pts
                ? (frame, pts)
                : null;

        this.Restart();
        return null;
    }
}

/// <summary>
///     The workflows, variables and overlays of a feed.
/// </summary>
/// <param name="Workflows">The workflows in order, including disabled ones.</param>
/// <param name="Variables">The default variable values by name.</param>
/// <param name="Overlays">The overlay image paths by name.</param>
public sealed record FeedAutomation
(
    IReadOnlyList<FeedWorkflow> Workflows,
    IReadOnlyDictionary<string, string> Variables,
    IReadOnlyDictionary<string, string> Overlays
)
{
    /// <summary>
    ///     An automation without any content.
    /// </summary>
    public static readonly FeedAutomation Empty = new([], FrozenDictionary<string, string>.Empty,
        FrozenDictionary<string, string>.Empty);
}

/// <summary>
///     The services and bookkeeping of a running feed.
/// </summary>
/// <param name="context">The shared state of the feed.</param>
/// <param name="broadcaster">Sends the video to the receivers.</param>
/// <param name="runner">Runs the workflows of the feed.</param>
/// <param name="logger">The logger of the feed.</param>
/// <param name="stop">Stops the feed when cancelled.</param>
public sealed class FeedRuntime
(
    FeedContext context,
    TransportStreamBroadcaster broadcaster,
    WorkflowRunner runner,
    ILogger logger,
    CancellationTokenSource stop
)
{
    /// <summary>
    ///     The task that runs the pipeline and the workflow scheduler.
    /// </summary>
    public Task Run { get; set; } = Task.CompletedTask;

    /// <summary>
    ///     The update time of the applied settings.
    /// </summary>
    public DateTimeOffset Updated { get; set; }

    /// <summary>
    ///     The update time of the applied automation.
    /// </summary>
    public DateTimeOffset AutomationUpdated { get; set; }

    /// <summary>
    ///     The time of the last handled restart request, or <see langword="null" /> when there was none.
    /// </summary>
    public DateTimeOffset? RestartRequested { get; set; }

    /// <summary>
    ///     The broadcaster that sends the video to the receivers.
    /// </summary>
    public TransportStreamBroadcaster Broadcaster => broadcaster;

    /// <summary>
    ///     The shared state of the feed.
    /// </summary>
    public FeedContext Context => context;

    /// <summary>
    ///     The logger of the feed.
    /// </summary>
    public ILogger Logger => logger;

    /// <summary>
    ///     The runner for the workflows of the feed.
    /// </summary>
    public WorkflowRunner Runner => runner;

    /// <summary>
    ///     The source that stops the feed when cancelled.
    /// </summary>
    public CancellationTokenSource Stop => stop;
}
