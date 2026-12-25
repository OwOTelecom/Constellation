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

using Constellation.Core.Database;
using Constellation.Core.Database.Entities;
using Constellation.Core.Shared;
using Constellation.Core.Shared.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Constellation.Server.SCMT.Services;

/// <summary>
///     Manages video feeds, their automation and their images.
/// </summary>
/// <param name="factory">Creates database contexts.</param>
public sealed class FeedService(IDbContextFactory<DatabaseContext> factory)
{
    /// <summary>
    ///     The supported image extensions and their content types.
    /// </summary>
    public static readonly (string Extension, string ContentType)[] ImageTypes =
    [
        (".png", "image/png"), (".jpg", "image/jpeg"), (".jpeg", "image/jpeg"), (".webp", "image/webp"), (".bmp", "image/bmp"),
    ];

    /// <summary>
    ///     Creates a disabled feed, optionally as a copy of another.
    /// </summary>
    /// <param name="name">The feed name, which is trimmed.</param>
    /// <param name="copyFrom">The feed to copy, or <see langword="null" /> for default settings.</param>
    /// <returns>The created feed.</returns>
    public async Task<Feed> CreateAsync(string name, Guid? copyFrom)
    {
        await using DatabaseContext db = await factory.CreateDbContextAsync();
        Feed? source = copyFrom is { } id
            ? await db.Feeds.AsNoTracking()
                .AsSplitQuery()
                .Include(f => f.Workflows)
                .ThenInclude(w => w.Steps.OrderBy(step => step.Order))
                .Include(f => f.Variables)
                .Include(f => f.Assets)
                .FirstOrDefaultAsync(f => f.Id == id)
            : null;
        Feed feed = new()
        {
            Name     = name.Trim(),
            Enabled  = false,
            Settings = source?.Settings ?? new FeedSettings().ToJson(),
        };
        if (source is not null)
        {
            feed.Workflows.AddRange(source.Workflows.Select(w => Copy(w, feed.Id, Guid.NewGuid())));
            feed.Variables.AddRange(source.Variables.Select(v => new FeedVariable
            {
                Name  = v.Name,
                Value = v.Value,
            }));
            feed.Assets.AddRange(source.Assets.Select(a => new FeedAsset
            {
                Kind     = a.Kind,
                FileName = a.FileName,
                Content  = a.Content,
            }));
        }

        db.Feeds.Add(feed);
        await SaveAsync(db);
        return feed;
    }

    /// <summary>
    ///     Deletes a feed.
    /// </summary>
    /// <param name="id">The feed ID.</param>
    /// <returns>A task that completes when the feed is deleted.</returns>
    public async Task DeleteAsync(Guid id)
    {
        await using DatabaseContext db = await factory.CreateDbContextAsync();
        await db.Feeds.Where(feed => feed.Id == id).ExecuteDeleteAsync();
        await db.NotifyChangedAsync();
    }

    /// <summary>
    ///     Deletes an uploaded overlay and clears it as the feed's default.
    /// </summary>
    /// <param name="id">The feed ID.</param>
    /// <param name="fileName">The overlay file name.</param>
    /// <returns>A task that completes when the overlay is deleted.</returns>
    /// <exception cref="KeyNotFoundException">The feed does not exist.</exception>
    public Task DeleteOverlayAsync(Guid id, string fileName) => this.UpdateAsync(id, async (db, feed) =>
    {
        await Assets(db, id, FeedAssetKind.Overlay).Where(asset => asset.FileName == fileName).ExecuteDeleteAsync();
        FeedSettings settings = FeedSettings.FromJson(feed.Settings);
        if (settings.Video.Overlay.Image == fileName)
        {
            settings.Video.Overlay.Image  = null;
            (feed.Settings, feed.Updated) = (settings.ToJson(), DateTimeOffset.UtcNow);
        }

        feed.AutomationUpdated = DateTimeOffset.UtcNow;
    });

    /// <summary>
    ///     Deletes a feed variable that no workflow sets.
    /// </summary>
    /// <param name="feedId">The feed ID.</param>
    /// <param name="name">The variable name.</param>
    /// <returns>A task that completes when the variable is deleted.</returns>
    /// <exception cref="KeyNotFoundException">The feed does not exist.</exception>
    /// <exception cref="InvalidOperationException">A workflow still sets the variable.</exception>
    public Task DeleteVariableAsync(Guid feedId, string name) => this.UpdateAsync(feedId, async (db, feed) =>
    {
        if (await db.WorkflowSteps.AnyAsync(s => s.Variable == name &&
                                                 db.FeedWorkflows.Any(w => w.Id == s.WorkflowId && w.FeedId == feedId)))
            throw new InvalidOperationException($"{name} is still set by a workflow, remove those steps first.");

        await db.FeedVariables.Where(v => v.FeedId == feedId && v.Name == name).ExecuteDeleteAsync();
        feed.AutomationUpdated = DateTimeOffset.UtcNow;
    });

    /// <summary>
    ///     Deletes a workflow from a feed.
    /// </summary>
    /// <param name="feedId">The feed ID.</param>
    /// <param name="workflowId">The workflow ID.</param>
    /// <returns>A task that completes when the workflow is deleted.</returns>
    /// <exception cref="KeyNotFoundException">The feed does not exist.</exception>
    public Task DeleteWorkflowAsync(Guid feedId, Guid workflowId) => this.UpdateAsync(feedId, async (db, feed) =>
    {
        await db.FeedWorkflows.Where(w => w.Id == workflowId && w.FeedId == feedId).ExecuteDeleteAsync();
        feed.AutomationUpdated = DateTimeOffset.UtcNow;
    });

    /// <summary>
    ///     Gets a feed image, falling back to the built-in images.
    /// </summary>
    /// <param name="id">The feed ID.</param>
    /// <param name="kind">The kind of image.</param>
    /// <param name="fileName">The file name, or <see langword="null" /> for any image of that kind.</param>
    /// <returns>The file name and content, or <see langword="null" /> when there is no such image.</returns>
    public async Task<(string FileName, byte[] Content)?> GetAssetAsync(Guid id, FeedAssetKind kind, string? fileName)
    {
        await using DatabaseContext db = await factory.CreateDbContextAsync();
        FeedAsset? asset = await Assets(db, id, kind)
            .AsNoTracking()
            .FirstOrDefaultAsync(a => fileName == null || a.FileName == fileName);
        return asset is not null
            ? (asset.FileName, asset.Content)
            : kind == FeedAssetKind.CueReference
                ? (BuiltInCueReference.Name, BuiltInCueReference.Content)
                : fileName is not null && BuiltInOverlays.Images.TryGetValue(fileName, out byte[]? content)
                    ? (fileName, content)
                    : null;
    }

    /// <summary>
    ///     Gets a feed with its workflows, variables and asset names.
    /// </summary>
    /// <param name="id">The feed ID.</param>
    /// <returns>The feed, or <see langword="null" /> when it does not exist.</returns>
    /// <remarks>The assets are returned without their content.</remarks>
    public async Task<Feed?> GetFeedAsync(Guid id)
    {
        await using DatabaseContext db = await factory.CreateDbContextAsync();
        if (await db.Feeds.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id) is not { } feed) return null;

        feed.Workflows = await db.FeedWorkflows.AsNoTracking()
            .Include(w => w.Steps.OrderBy(step => step.Order))
            .Where(w => w.FeedId == id)
            .OrderBy(w => w.Order)
            .ToListAsync();
        feed.Variables = await db.FeedVariables.AsNoTracking().Where(v => v.FeedId == id).OrderBy(v => v.Name).ToListAsync();
        feed.Assets = await db.FeedAssets.AsNoTracking()
            .Where(asset => asset.FeedId == id)
            .OrderBy(asset => asset.FileName)
            .Select(asset => new FeedAsset
            {
                FeedId   = asset.FeedId,
                Kind     = asset.Kind,
                FileName = asset.FileName,
            })
            .ToListAsync();
        return feed;
    }

    /// <summary>
    ///     Gets all feeds without their related items.
    /// </summary>
    /// <returns>The feeds, ordered by name.</returns>
    public async Task<IReadOnlyList<Feed>> GetFeedsAsync()
    {
        await using DatabaseContext db = await factory.CreateDbContextAsync();
        return await db.Feeds.AsNoTracking().OrderBy(feed => feed.Name).ToListAsync();
    }

    /// <summary>
    ///     Gets the eight most recent workflow run requests of a feed.
    /// </summary>
    /// <param name="feedId">The feed ID.</param>
    /// <returns>The requests, newest first.</returns>
    public async Task<IReadOnlyList<WorkflowRequest>> GetRequestsAsync(Guid feedId)
    {
        await using DatabaseContext db = await factory.CreateDbContextAsync();
        return await db.WorkflowRequests.AsNoTracking()
            .Where(r => r.FeedId == feedId)
            .OrderByDescending(r => r.Requested)
            .Take(8)
            .ToListAsync();
    }

    /// <summary>
    ///     Moves a workflow among those with the same trigger group.
    /// </summary>
    /// <param name="feedId">The feed ID.</param>
    /// <param name="workflowId">The workflow ID.</param>
    /// <param name="delta">The offset of the workflow to swap with. Negative values move it up.</param>
    /// <returns>A task that completes when the order is saved.</returns>
    /// <exception cref="KeyNotFoundException">The feed does not exist.</exception>
    public Task MoveWorkflowAsync(Guid feedId, Guid workflowId, int delta) => this.UpdateAsync(feedId, async (db, feed) =>
    {
        List<FeedWorkflow> workflows = await db.FeedWorkflows.Where(w => w.FeedId == feedId).OrderBy(w => w.Order).ToListAsync();
        if (workflows.Find(w => w.Id == workflowId) is not { } moving) return;

        List<FeedWorkflow> peers = workflows.FindAll(w => Group(w.Trigger) == Group(moving.Trigger));
        int from = peers.IndexOf(moving), to = from + delta;
        if (to < 0 || to >= peers.Count) return;

        (moving.Order, peers[to].Order) = (peers[to].Order, moving.Order);
        feed.AutomationUpdated          = DateTimeOffset.UtcNow;
    });

    /// <summary>
    ///     Requests a run of a workflow.
    /// </summary>
    /// <param name="workflow">The workflow to run.</param>
    /// <param name="user">The name of the requesting user.</param>
    /// <returns>A task that completes when the request is saved.</returns>
    public async Task RequestRunAsync(FeedWorkflow workflow, string user)
    {
        await using DatabaseContext db = await factory.CreateDbContextAsync();
        db.WorkflowRequests.Add(new WorkflowRequest
        {
            FeedId       = workflow.FeedId,
            WorkflowId   = workflow.Id,
            WorkflowName = workflow.Name,
            User         = user,
        });
        await SaveAsync(db);
    }

    /// <summary>
    ///     Requests a restart of a feed.
    /// </summary>
    /// <param name="id">The feed ID.</param>
    /// <returns>A task that completes when the request is saved.</returns>
    /// <exception cref="KeyNotFoundException">The feed does not exist.</exception>
    public Task RestartAsync(Guid id) => this.UpdateAsync(id, (_, feed) =>
    {
        feed.RestartRequested = DateTimeOffset.UtcNow;
        return Task.CompletedTask;
    });

    /// <summary>
    ///     Saves the name, state and settings of a feed.
    /// </summary>
    /// <param name="id">The feed ID.</param>
    /// <param name="name">The feed name, which is trimmed.</param>
    /// <param name="enabled">Whether the feed is enabled.</param>
    /// <param name="settings">The feed settings.</param>
    /// <returns>A task that completes when the feed is saved.</returns>
    /// <exception cref="KeyNotFoundException">The feed does not exist.</exception>
    /// <exception cref="InvalidOperationException">
    ///     The settings are invalid or their default overlay no longer exists.
    /// </exception>
    public Task SaveAsync(Guid id, string name, bool enabled, FeedSettings settings) => this.UpdateAsync(id, async (db, feed) =>
    {
        if (settings.Video.Overlay.Image is { } overlay &&
            !BuiltInOverlays.Contains(overlay) &&
            !await Assets(db, id, FeedAssetKind.Overlay).AnyAsync(asset => asset.FileName == overlay))
            throw new InvalidOperationException($"The default overlay {overlay} no longer exists.");
        if (settings.Error() is { } error) throw new InvalidOperationException(error);

        (feed.Name, feed.Enabled, feed.Settings, feed.Updated) = (name.Trim(), enabled, settings.ToJson(), DateTimeOffset.UtcNow);
    });

    /// <summary>
    ///     Saves an overlay image, replacing any with the same name.
    /// </summary>
    /// <param name="id">The feed ID.</param>
    /// <param name="fileName">The overlay file name.</param>
    /// <param name="content">The image content.</param>
    /// <returns>A task that completes when the overlay is saved.</returns>
    /// <exception cref="KeyNotFoundException">The feed does not exist.</exception>
    /// <exception cref="InvalidOperationException">A built-in overlay has the same name.</exception>
    public Task SaveOverlayAsync(Guid id, string fileName, byte[] content) => this.UpdateAsync(id, async (db, feed) =>
    {
        if (BuiltInOverlays.Contains(fileName))
            throw new InvalidOperationException($"{fileName} is the name of a built-in overlay, rename the file first.");

        await Assets(db, id, FeedAssetKind.Overlay).Where(asset => asset.FileName == fileName).ExecuteDeleteAsync();
        db.FeedAssets.Add(new FeedAsset
        {
            FeedId   = id,
            Kind     = FeedAssetKind.Overlay,
            FileName = fileName,
            Content  = content,
        });
        feed.AutomationUpdated = DateTimeOffset.UtcNow;
    });

    /// <summary>
    ///     Adds a feed variable or updates its default value.
    /// </summary>
    /// <param name="feedId">The feed ID.</param>
    /// <param name="name">The variable name, which is trimmed.</param>
    /// <param name="value">The default value, which is trimmed.</param>
    /// <returns>A task that completes when the variable is saved.</returns>
    /// <exception cref="KeyNotFoundException">The feed does not exist.</exception>
    /// <exception cref="InvalidOperationException">The name or value is invalid.</exception>
    public Task SaveVariableAsync(Guid feedId, string name, string value) => this.UpdateAsync(feedId, async (db, feed) =>
    {
        FeedVariable variable = new()
        {
            FeedId = feedId,
            Name   = name.Trim(),
            Value  = value.Trim(),
        };
        if (variable.Error() is { } error) throw new InvalidOperationException(error);

        if (await db.FeedVariables.FirstOrDefaultAsync(v => v.FeedId == feedId && v.Name == variable.Name) is { } existing)
            existing.Value = variable.Value;
        else
            db.FeedVariables.Add(variable);
        feed.AutomationUpdated = DateTimeOffset.UtcNow;
    });

    /// <summary>
    ///     Updates a workflow and its steps, or adds it last when it is new.
    /// </summary>
    /// <param name="workflow">The workflow to save.</param>
    /// <returns>A task that completes when the workflow is saved.</returns>
    /// <exception cref="KeyNotFoundException">The feed does not exist.</exception>
    /// <exception cref="InvalidOperationException">
    ///     The workflow is invalid or uses a missing variable or overlay.
    /// </exception>
    public Task SaveWorkflowAsync(FeedWorkflow workflow) => this.UpdateAsync(workflow.FeedId, async (db, feed) =>
    {
        FeedWorkflow copy = Copy(workflow, feed.Id, workflow.Id);
        if (copy.Error() is { } error) throw new InvalidOperationException(error);

        HashSet<string> variables = await db.FeedVariables.Where(v => v.FeedId == feed.Id).Select(v => v.Name).ToHashSetAsync();
        if (copy.Steps.FirstOrDefault(s => s.Kind == WorkflowStepKind.Variable && !variables.Contains(s.Variable!)) is { } step)
            throw new InvalidOperationException($"The variable {step.Variable} no longer exists.");

        string[] overlays =
        [
            .. copy.Steps.Where(s => s.Kind == WorkflowStepKind.Overlay &&
                                     s.Overlay != WorkflowStep.PreviousOverlay &&
                                     !BuiltInOverlays.Contains(s.Overlay))
                .Select(s => s.Overlay)
                .OfType<string>()
                .Distinct(),
        ];
        if (overlays.Length > 0)
        {
            List<string> uploaded = await Assets(db, feed.Id, FeedAssetKind.Overlay)
                .Where(asset => overlays.Contains(asset.FileName))
                .Select(asset => asset.FileName)
                .ToListAsync();
            if (overlays.Except(uploaded).FirstOrDefault() is { } missing)
                throw new InvalidOperationException($"The overlay {missing} no longer exists.");
        }

        if (await db.FeedWorkflows.FirstOrDefaultAsync(w => w.Id == workflow.Id && w.FeedId == feed.Id) is { } existing)
        {
            await db.WorkflowSteps.Where(s => s.WorkflowId == workflow.Id).ExecuteDeleteAsync();
            copy.Order = existing.Order;
            db.Entry(existing).CurrentValues.SetValues(copy);
            db.WorkflowSteps.AddRange(copy.Steps);
        }
        else
        {
            copy.Order = (await db.FeedWorkflows.Where(w => w.FeedId == feed.Id).MaxAsync(w => (int?)w.Order) ?? -1) + 1;
            db.FeedWorkflows.Add(copy);
        }

        feed.AutomationUpdated = DateTimeOffset.UtcNow;
    });

    /// <summary>
    ///     Replaces or removes the cue reference image of a feed.
    /// </summary>
    /// <param name="id">The feed ID.</param>
    /// <param name="fileName">The file name, or <see langword="null" /> to restore the built-in image.</param>
    /// <param name="content">The image content, or <see langword="null" /> to restore the built-in image.</param>
    /// <returns>A task that completes when the change is saved.</returns>
    /// <exception cref="KeyNotFoundException">The feed does not exist.</exception>
    /// <exception cref="ArgumentException">Only one of the file name and content is given.</exception>
    public Task SetCueReferenceAsync(Guid id, string? fileName, byte[]? content) => this.UpdateAsync(id, async (db, feed) =>
    {
        if (fileName is null != content is null)
            throw new ArgumentException("A cue reference needs both a file name and its content, or neither to remove it.");

        await Assets(db, id, FeedAssetKind.CueReference).ExecuteDeleteAsync();
        if (fileName is not null && content is not null)
            db.FeedAssets.Add(new FeedAsset
            {
                FeedId   = id,
                Kind     = FeedAssetKind.CueReference,
                FileName = fileName,
                Content  = content,
            });

        feed.Updated = DateTimeOffset.UtcNow;
    });

    /// <summary>
    ///     Assigns exactly the given Stars to a feed.
    /// </summary>
    /// <param name="feedId">The feed ID.</param>
    /// <param name="starIds">The Stars to assign. Any others are removed from the feed.</param>
    /// <returns>A task that completes when the assignment is saved.</returns>
    public async Task SetStarsAsync(Guid feedId, IReadOnlySet<Guid> starIds)
    {
        await using DatabaseContext db = await factory.CreateDbContextAsync();
        Guid[] ids = [.. starIds];
        foreach (Star star in await db.Stars.Where(star => star.FeedId == feedId || ids.Contains(star.Id)).ToListAsync())
            star.FeedId = starIds.Contains(star.Id)
                ? feedId
                : null;
        await SaveAsync(db);
    }

    private async Task UpdateAsync(Guid id, Func<DatabaseContext, Feed, Task> update)
    {
        await using DatabaseContext db = await factory.CreateDbContextAsync();
        await using IDbContextTransaction transaction = await db.Database.BeginTransactionAsync();
        await update(db,
            await db.Feeds.FirstOrDefaultAsync(feed => feed.Id == id) ?? throw new KeyNotFoundException($"Feed {id} not found."));
        await SaveAsync(db);
        await transaction.CommitAsync();
    }

    /// <summary>
    ///     Copies a workflow, clearing the fields that do not apply to it.
    /// </summary>
    /// <param name="workflow">The workflow to copy.</param>
    /// <param name="feedId">The feed that owns the copy.</param>
    /// <param name="id">The ID of the copy.</param>
    /// <returns>The copy, with its steps numbered in order.</returns>
    public static FeedWorkflow Copy(FeedWorkflow workflow, Guid feedId, Guid id) => new()
    {
        Id      = id,
        FeedId  = feedId,
        Order   = workflow.Order,
        Name    = workflow.Name.Trim(),
        Enabled = workflow.Enabled,
        Trigger = workflow.Trigger,
        At = workflow.Trigger == WorkflowTrigger.Schedule
            ? workflow.At
            : TimeSpan.Zero,
        Every = workflow.Trigger == WorkflowTrigger.Schedule
            ? workflow.Every
            : null,
        Button  = workflow.Button,
        Confirm = workflow.Confirm,
        Steps   = [.. workflow.Steps.Select((s, i) => CopyStep(s, id, i, workflow.Timed(s)))],
    };

    /// <summary>
    ///     Describes the current state of a feed.
    /// </summary>
    /// <param name="feed">The feed to describe.</param>
    /// <returns>The status text and its style name.</returns>
    /// <remarks>A feed without a status update in the last 20 seconds is shown as offline.</remarks>
    public static (string Text, string Style) Describe(Feed feed) =>
        feed.StatusUpdated is not { } updated || DateTimeOffset.UtcNow - updated > TimeSpan.FromSeconds(20)
            ? ("Video Offline", "danger")
            : !feed.Enabled
                ? ("Disabled", "secondary")
                : feed.Running
                    ? ("Streaming", "success")
                    : (feed.Status ?? "Starting", "warning");

    /// <summary>
    ///     Gets the trigger under which a workflow is grouped.
    /// </summary>
    /// <param name="trigger">The workflow trigger.</param>
    /// <returns><see cref="WorkflowTrigger.CueWindow" /> for all cue triggers, otherwise the same trigger.</returns>
    public static WorkflowTrigger Group
        (WorkflowTrigger trigger) => trigger is WorkflowTrigger.CueDetect or WorkflowTrigger.CueMissed
        ? WorkflowTrigger.CueWindow
        : trigger;

    /// <summary>
    ///     Gets the content type of an image from its extension.
    /// </summary>
    /// <param name="fileName">The file name.</param>
    /// <returns>The content type, or <see langword="null" /> when the extension is not supported.</returns>
    public static string? ImageContentType(string fileName) => Array.Find(ImageTypes,
            type => type.Extension.Equals(Path.GetExtension(fileName), StringComparison.OrdinalIgnoreCase))
        .ContentType;

    /// <summary>
    ///     Gets the names of the overlays available to a feed.
    /// </summary>
    /// <param name="feed">The feed, loaded with its assets.</param>
    /// <returns>The built-in overlays followed by the uploaded ones.</returns>
    public static IReadOnlyList<string> Overlays(Feed feed) =>
    [
        .. BuiltInOverlays.Names.Union(feed.Assets.Where(a => a.Kind == FeedAssetKind.Overlay).Select(a => a.FileName)),
    ];

    private static IQueryable<FeedAsset> Assets(DatabaseContext db, Guid feedId, FeedAssetKind kind) =>
        db.FeedAssets.Where(asset => asset.FeedId == feedId && asset.Kind == kind);

    private static WorkflowStep CopyStep(WorkflowStep step, Guid workflowId, int order, bool timed) => new()
    {
        WorkflowId = workflowId,
        Order      = order,
        Kind       = step.Kind,
        Command    = step.Command?.Trim(),
        StarIds    = step.StarIds,
        Offset = timed
            ? step.Offset
            : TimeSpan.Zero,
        Duration = step switch
        {
            { Kind: WorkflowStepKind.Wait } or { Loads: true } => step.Duration,
            { Kind: WorkflowStepKind.Overlay, Transition: not OverlayTransition.Cut } => step.Duration,
            _ => TimeSpan.Zero,
        },
        Overlay = NullIfBlank(step.Overlay),
        Transition = step.Kind == WorkflowStepKind.Overlay
            ? step.Transition
            : OverlayTransition.Cut,
        Variable     = NullIfBlank(step.Variable),
        Value        = step.Value,
        NextCueOnly  = step is { NextCueOnly: true, Value: not null },
        Action       = step.Action,
        Presentation = NullIfBlank(step.Presentation),
        Flavor = step.Loads
            ? NullIfBlank(step.Flavor)
            : null,
        Options = step.Loads
            ? NullIfBlank(step.Options)
            : null,
        WaitForEnd = step is { Loads: true, Action: PresentationAction.Play, WaitForEnd: true },
    };

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value)
        ? null
        : value.Trim();

    private static async Task SaveAsync(DatabaseContext db)
    {
        await db.SaveChangesAsync();
        await db.NotifyChangedAsync();
    }
}
