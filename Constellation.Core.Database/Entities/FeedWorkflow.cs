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

using System.ComponentModel.DataAnnotations;

namespace Constellation.Core.Database.Entities;

/// <summary>
///     Events that start a <see cref="FeedWorkflow" />.
/// </summary>
public enum WorkflowTrigger
{
    /// <summary>
    ///     A user presses the workflow's button.
    /// </summary>
    Manual,
    /// <summary>
    ///     A Star connects to the feed.
    /// </summary>
    Subscribed,
    /// <summary>
    ///     A scheduled time is reached.
    /// </summary>
    Schedule,
    /// <summary>
    ///     A cue window opens.
    /// </summary>
    CueWindow,
    /// <summary>
    ///     A cue is detected.
    /// </summary>
    CueDetect,
    /// <summary>
    ///     A cue window closes without a detected cue.
    /// </summary>
    CueMissed,
}

/// <summary>
///     Button colors for workflows that are run manually.
/// </summary>
public enum WorkflowButton
{
    /// <summary>
    ///     A gray button.
    /// </summary>
    Secondary,
    /// <summary>
    ///     A blue button.
    /// </summary>
    Primary,
    /// <summary>
    ///     A green button.
    /// </summary>
    Success,
    /// <summary>
    ///     An amber button.
    /// </summary>
    Warning,
    /// <summary>
    ///     A red button.
    /// </summary>
    Danger,
}

/// <summary>
///     Actions a <see cref="WorkflowStep" /> can perform.
/// </summary>
public enum WorkflowStepKind
{
    /// <summary>
    ///     Sends a command to Stars.
    /// </summary>
    Command,
    /// <summary>
    ///     Waits before the next step.
    /// </summary>
    Wait,
    /// <summary>
    ///     Switches the overlay.
    /// </summary>
    Overlay,
    /// <summary>
    ///     Sets or resets a variable.
    /// </summary>
    Variable,
    /// <summary>
    ///     Controls a presentation on Stars.
    /// </summary>
    Presentation,
}

/// <summary>
///     Actions a presentation step can perform.
/// </summary>
public enum PresentationAction
{
    /// <summary>
    ///     Loads and runs the presentation.
    /// </summary>
    Play,
    /// <summary>
    ///     Loads the presentation without running it.
    /// </summary>
    Load,
    /// <summary>
    ///     Runs a presentation that is already loaded.
    /// </summary>
    Run,
    /// <summary>
    ///     Cancels the presentation.
    /// </summary>
    Cancel,
}

/// <summary>
///     Transitions between overlays.
/// </summary>
public enum OverlayTransition
{
    /// <summary>
    ///     Switches immediately.
    /// </summary>
    Cut,
    /// <summary>
    ///     Fades between the overlays.
    /// </summary>
    Fade,
    /// <summary>
    ///     Moves the video smoothly to its new position and size.
    /// </summary>
    Move,
}

/// <summary>
///     A sequence of steps that automates a <see cref="Feed" />.
/// </summary>
public sealed class FeedWorkflow
{
    /// <summary>
    ///     Unique identifier of the workflow.
    /// </summary>
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>
    ///     Identifier of the feed that owns the workflow.
    /// </summary>
    public Guid FeedId { get; init; }

    /// <summary>
    ///     Position of the workflow within its feed.
    /// </summary>
    public int Order { get; set; }

    /// <summary>
    ///     Display name of the workflow.
    /// </summary>
    [Required]
    [StringLength(64)]
    public string Name { get; set; } = "";

    /// <summary>
    ///     Whether the workflow can run.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    ///     Event that starts the workflow.
    /// </summary>
    public WorkflowTrigger Trigger { get; set; }

    /// <summary>
    ///     Server time of day for <see cref="WorkflowTrigger.Schedule" /> workflows.
    /// </summary>
    public TimeSpan At { get; set; }

    /// <summary>
    ///     Repeat interval of a scheduled workflow, or <see langword="null" /> to run once a day.
    /// </summary>
    public TimeSpan? Every { get; set; }

    /// <summary>
    ///     Color of the button that runs the workflow manually.
    /// </summary>
    public WorkflowButton Button { get; set; }

    /// <summary>
    ///     Whether to ask for confirmation before running the workflow manually.
    /// </summary>
    public bool Confirm { get; set; }

    /// <summary>
    ///     Steps of the workflow.
    /// </summary>
    public List<WorkflowStep> Steps { get; init; } = [];

    /// <summary>
    ///     Checks the workflow and its steps for problems.
    /// </summary>
    /// <returns>The first error message, or <see langword="null" /> when the workflow is valid.</returns>
    public string? Error() => this switch
    {
        _ when string.IsNullOrWhiteSpace(this.Name) => "The workflow needs a name.",
        { Steps.Count: 0 } => "The workflow has no steps.",
        { Trigger: WorkflowTrigger.Schedule } when this.At < TimeSpan.Zero || this.At >= TimeSpan.FromDays(1) =>
            "The scheduled time must be within a day.",
        { Trigger: WorkflowTrigger.Schedule, Every: { } every } when every <= TimeSpan.Zero || every > TimeSpan.FromDays(1) =>
            "The repeat interval must be more than zero and at most a day.",
        _ => this.Steps.Select((step, i) => step.Error() is { } error
                ? $"Step {i + 1}: {error}"
                : null)
            .FirstOrDefault(error => error is not null),
    };

    /// <summary>
    ///     Determines whether a step's <see cref="WorkflowStep.Offset" /> applies.
    /// </summary>
    /// <param name="step">The step to check.</param>
    /// <returns><see langword="true" /> when the step is timed from a cue or an earlier overlay switch.</returns>
    public bool Timed(WorkflowStep step) => step.Kind is not (WorkflowStepKind.Wait or WorkflowStepKind.Variable) &&
                                            (this.Trigger == WorkflowTrigger.CueDetect ||
                                             this.Steps.TakeWhile(previous => previous != step)
                                                 .Any(previous => previous.Kind == WorkflowStepKind.Overlay));
}

/// <summary>
///     A single step of a <see cref="FeedWorkflow" />.
/// </summary>
public sealed class WorkflowStep
{
    /// <summary>
    ///     Value of <see cref="Overlay" /> that restores the overlay active when the workflow started.
    /// </summary>
    public const string PreviousOverlay = "<previous>";

    private static readonly TimeSpan MaxWait = TimeSpan.FromDays(1);

    /// <summary>
    ///     Unique identifier of the step.
    /// </summary>
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>
    ///     Identifier of the workflow that owns the step.
    /// </summary>
    public Guid WorkflowId { get; init; }

    /// <summary>
    ///     Position of the step within its workflow.
    /// </summary>
    public int Order { get; init; }

    /// <summary>
    ///     Action the step performs. It determines which other properties apply.
    /// </summary>
    public WorkflowStepKind Kind { get; init; }

    /// <summary>
    ///     Command to send. It may contain <c>{Name}</c> variable tokens.
    /// </summary>
    [StringLength(2048)]
    public string? Command { get; set; }

    /// <summary>
    ///     Identifiers of the targeted Stars. Empty targets all Stars.
    /// </summary>
    public Guid[] StarIds { get; set; } = [];

    /// <summary>
    ///     Offset from the cue or overlay switch. It may be negative.
    /// </summary>
    public TimeSpan Offset { get; set; }

    /// <summary>
    ///     Length of the wait, overlay transition or presentation.
    /// </summary>
    public TimeSpan Duration { get; set; }

    /// <summary>
    ///     Overlay to switch to, or <see langword="null" /> for the feed default.
    /// </summary>
    [StringLength(255)]
    public string? Overlay { get; set; }

    /// <summary>
    ///     Transition used to switch the overlay.
    /// </summary>
    public OverlayTransition Transition { get; set; }

    /// <summary>
    ///     Name of the variable to set.
    /// </summary>
    [StringLength(FeedVariable.MaxNameLength)]
    public string? Variable { get; set; }

    /// <summary>
    ///     Value to set, or <see langword="null" /> to reset the variable to its default.
    /// </summary>
    [StringLength(FeedVariable.MaxValueLength)]
    public string? Value { get; set; }

    /// <summary>
    ///     Whether the value only applies to the next cue.
    /// </summary>
    public bool NextCueOnly { get; set; }

    /// <summary>
    ///     Action to perform on the presentation.
    /// </summary>
    public PresentationAction Action { get; set; }

    /// <summary>
    ///     Presentation ID, or <see langword="null" /> to use the current generated ID.
    /// </summary>
    [StringLength(64)]
    public string? Presentation { get; set; }

    /// <summary>
    ///     Flavor of the presentation to load.
    /// </summary>
    [StringLength(255)]
    public string? Flavor { get; set; }

    /// <summary>
    ///     Additional arguments for loading the presentation.
    /// </summary>
    [StringLength(FeedVariable.MaxValueLength)]
    public string? Options { get; set; }

    /// <summary>
    ///     Whether later steps wait for the presentation to end.
    /// </summary>
    public bool WaitForEnd { get; set; }

    /// <summary>
    ///     Whether the step loads a presentation.
    /// </summary>
    public bool Loads => this is
        { Kind: WorkflowStepKind.Presentation, Action: PresentationAction.Play or PresentationAction.Load };

    /// <summary>
    ///     Checks the step for problems.
    /// </summary>
    /// <returns>The error message, or <see langword="null" /> when the step is valid.</returns>
    public string? Error() => this switch
    {
        _ when this.Offset.Duration() > MaxWait => "The offset must be within a day.",
        { Kind: WorkflowStepKind.Command } when string.IsNullOrWhiteSpace(this.Command) => "The command is empty.",
        { Kind: WorkflowStepKind.Wait } when this.Duration <= TimeSpan.Zero || this.Duration > MaxWait =>
            "The wait must be more than zero and at most a day.",
        { Kind: WorkflowStepKind.Overlay } when this.Transition != OverlayTransition.Cut &&
                                                (this.Duration <= TimeSpan.Zero || this.Duration > TimeSpan.FromSeconds(10)) =>
            "The transition must take more than zero and at most 10 seconds.",
        { Kind: WorkflowStepKind.Variable } when this.Variable is null => "No variable is chosen.",
        { Kind: WorkflowStepKind.Variable } => FeedState.ValueError(this.Value ?? ""),
        { Loads: true } when string.IsNullOrWhiteSpace(this.Flavor) => "The presentation needs a flavor.",
        { Loads: true } when this.Duration <= TimeSpan.Zero || this.Duration > MaxWait =>
            "The presentation must last more than zero and at most a day.",
        { Kind: WorkflowStepKind.Presentation } => new[]
            {
                this.Presentation, this.Flavor, this.Options,
            }.Select(value => FeedState.ValueError(value ?? ""))
            .FirstOrDefault(error => error is not null),
        _ => null,
    };

    /// <summary>
    ///     Determines whether the step targets a Star.
    /// </summary>
    /// <param name="starId">The identifier of the Star.</param>
    /// <returns><see langword="true" /> when the Star is listed or the step targets all Stars.</returns>
    public bool Targets(Guid starId) => this.StarIds.Length == 0 || this.StarIds.Contains(starId);
}

/// <summary>
///     A user's request to run a <see cref="FeedWorkflow" /> on the Video server.
/// </summary>
public sealed class WorkflowRequest
{
    /// <summary>
    ///     Value of <see cref="Result" /> for a workflow that completed.
    /// </summary>
    public const string Completed = "Completed";
    /// <summary>
    ///     Value of <see cref="Result" /> for a workflow that is still running.
    /// </summary>
    public const string Running = "Running";

    /// <summary>
    ///     Maximum age at which the Video server still runs a request.
    /// </summary>
    public static readonly TimeSpan Expiry = TimeSpan.FromSeconds(30);

    /// <summary>
    ///     Unique identifier of the request.
    /// </summary>
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>
    ///     Identifier of the feed that owns the workflow.
    /// </summary>
    public Guid FeedId { get; init; }

    /// <summary>
    ///     Identifier of the workflow to run.
    /// </summary>
    public Guid WorkflowId { get; init; }

    /// <summary>
    ///     Name of the workflow at the time of the request.
    /// </summary>
    [StringLength(64)]
    public string WorkflowName { get; init; } = "";

    /// <summary>
    ///     Name of the user who made the request.
    /// </summary>
    [StringLength(32)]
    public string User { get; init; } = "";

    /// <summary>
    ///     When the request was made.
    /// </summary>
    public DateTimeOffset Requested { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>
    ///     When the Video server picked up the request, or <see langword="null" /> while it is pending.
    /// </summary>
    public DateTimeOffset? Handled { get; init; }

    /// <summary>
    ///     Progress or outcome of the request, or <see langword="null" /> while it is pending.
    /// </summary>
    [StringLength(256)]
    public string? Result { get; init; }
}
