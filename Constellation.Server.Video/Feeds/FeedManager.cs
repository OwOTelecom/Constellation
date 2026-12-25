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

using System.Collections.Concurrent;
using System.Security.Cryptography;
using Constellation.Core.Database;
using Constellation.Core.Database.Entities;
using Constellation.Core.Shared;
using Constellation.Core.Shared.Configuration;
using Constellation.Server.Video.Exec;
using Constellation.Server.Video.Hubs;
using Constellation.Server.Video.Pipeline;
using Constellation.Server.Video.Workflows;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Serilog.Core;

namespace Constellation.Server.Video.Feeds;

/// <summary>
///     Starts, updates and stops feeds to match the database.
/// </summary>
/// <param name="factory">Creates the database contexts.</param>
/// <param name="hubContext">The hub the receivers are connected to.</param>
/// <param name="connections">The connected receivers.</param>
/// <param name="configuration">Provides the FFmpeg path.</param>
public sealed class FeedManager
(
    IDbContextFactory<DatabaseContext> factory,
    IHubContext<VideoHub> hubContext,
    StarConnections connections,
    IConfiguration configuration
)
{
    private static readonly ILogger Log = Serilog.Log.ForContext<FeedManager>();

    private readonly string ffmpegPath = configuration["FfmpegPath"] ?? "ffmpeg";
    private readonly ConcurrentDictionary<Guid, DateTimeOffset> invalid = new();
    private readonly ConcurrentDictionary<Guid, FeedRuntime> runtimes = new();

    /// <summary>
    ///     Finds a running feed.
    /// </summary>
    /// <param name="feedId">The ID of the feed.</param>
    /// <returns>The running feed, or <see langword="null" /> when there is none with this ID.</returns>
    public FeedRuntime? Find(Guid? feedId) => feedId is { } id
        ? this.runtimes.GetValueOrDefault(id)
        : null;

    /// <summary>
    ///     Applies all feed changes from the database.
    /// </summary>
    /// <param name="cancellationToken">Cancels the pass.</param>
    /// <returns>A task that completes when every feed was checked.</returns>
    /// <remarks>A feed with invalid settings does not run until its settings are updated.</remarks>
    public async Task ReconcileAsync(CancellationToken cancellationToken)
    {
        await using DatabaseContext db = await factory.CreateDbContextAsync(cancellationToken);
        Dictionary<Guid, FeedHead> feeds = await db.Feeds.AsNoTracking()
            .Where(feed => feed.Enabled)
            .Select(feed => new FeedHead(feed.Id, feed.Updated, feed.AutomationUpdated, feed.RestartRequested))
            .ToDictionaryAsync(feed => feed.Id, cancellationToken);

        foreach (FeedRuntime runtime in this.runtimes.Values.Where(runtime => !feeds.ContainsKey(runtime.Context.Id)))
            await this.StopAsync(runtime);
        foreach (Guid id in this.invalid.Keys.Where(id => !feeds.ContainsKey(id))) this.invalid.TryRemove(id, out _);

        foreach (FeedHead head in feeds.Values)
            try
            {
                await this.ReconcileAsync(db, head, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                Log.Error(exception, "Could not reconcile feed {FeedId}, retrying on the next pass", head.Id);
            }
    }

    /// <summary>
    ///     Starts the manually requested workflows and records rejected requests.
    /// </summary>
    /// <param name="cancellationToken">Cancels the pass.</param>
    /// <returns>
    ///     A task that completes when all open requests are claimed. The workflows continue in the background.
    /// </returns>
    /// <remarks>Requests older than one day are deleted.</remarks>
    public async Task RunRequestsAsync(CancellationToken cancellationToken)
    {
        await using DatabaseContext db = await factory.CreateDbContextAsync(cancellationToken);
        DateTimeOffset expired = DateTimeOffset.UtcNow - TimeSpan.FromDays(1);
        await db.WorkflowRequests.Where(r => r.Requested < expired).ExecuteDeleteAsync(cancellationToken);
        foreach (WorkflowRequest request in await db.WorkflowRequests.AsNoTracking()
                     .Where(r => r.Handled == null)
                     .OrderBy(r => r.Requested)
                     .ToListAsync(cancellationToken))
        {
            DateTimeOffset now = DateTimeOffset.UtcNow;
            FeedRuntime? runtime = this.Find(request.FeedId);
            FeedWorkflow? workflow = runtime?.Context.Automation.Workflows.FirstOrDefault(w => w.Id == request.WorkflowId);
            string result = now - request.Requested > WorkflowRequest.Expiry
                ? "Expired before the Video server picked it up."
                : runtime is null
                    ? "The feed isn't running."
                    : workflow is not { Enabled: true, Trigger: WorkflowTrigger.Manual }
                        ? "The workflow is disabled or no longer exists."
                        : WorkflowRequest.Running;
            int claimed = await db.WorkflowRequests.Where(r => r.Id == request.Id && r.Handled == null)
                .ExecuteUpdateAsync(r => r.SetProperty(x => x.Handled, now).SetProperty(x => x.Result, result),
                    cancellationToken);
            if (claimed == 0 || result != WorkflowRequest.Running) continue;

            Log.Information("Running workflow {Workflow} on feed {Feed} for {User}", workflow!.Name, runtime!.Context.Name,
                request.User);
            _ = this.CompleteAsync(runtime, workflow, request.Id);
        }
    }

    /// <summary>
    ///     Stops all running feeds.
    /// </summary>
    /// <returns>A task that completes when every feed has stopped.</returns>
    public Task StopAllAsync() => Task.WhenAll(this.runtimes.Values.Select(this.StopAsync));

    /// <summary>
    ///     Writes the status and changed state of all feeds to the database.
    /// </summary>
    /// <param name="cancellationToken">Cancels the update.</param>
    /// <returns>A task that completes when the status is saved.</returns>
    public async Task WriteStatusAsync(CancellationToken cancellationToken)
    {
        await using DatabaseContext db = await factory.CreateDbContextAsync(cancellationToken);
        DateTimeOffset now = DateTimeOffset.UtcNow;
        foreach (FeedRuntime runtime in this.runtimes.Values)
        {
            FeedContext feed = runtime.Context;
            string? status = Truncate(feed.Status), state = feed.TakeState();
            Guid[] stars =
            [
                .. runtime.Broadcaster.ConnectionIds.Select(connections.Find).OfType<Star>().Select(star => star.Id).Distinct(),
            ];
            try
            {
                await db.Feeds.Where(f => f.Id == feed.Id)
                    .ExecuteUpdateAsync(f => f
                        .SetProperty(x => x.Running, feed.Running)
                        .SetProperty(x => x.Status, status)
                        .SetProperty(x => x.StatusUpdated, now)
                        .SetProperty(x => x.LastCue, feed.LastCue)
                        .SetProperty(x => x.ConnectedStarIds, stars)
                        .SetProperty(x => x.State, x => state ?? x.State), cancellationToken);
            }
            catch when (state is not null)
            {
                feed.RestoreState();
                throw;
            }
        }

        Guid[] running = [.. this.runtimes.Keys], none = [];
        await db.Feeds.Where(f => !running.Contains(f.Id))
            .ExecuteUpdateAsync(f => f
                .SetProperty(x => x.Running, false)
                .SetProperty(x => x.Status, x => x.Enabled
                    ? x.Status
                    : "Stopped")
                .SetProperty(x => x.StatusUpdated, now)
                .SetProperty(x => x.ConnectedStarIds, none), cancellationToken);
    }

    private async Task<FeedRuntime?> AddAsync(DatabaseContext db, FeedHead head, CancellationToken cancellationToken)
    {
        if (this.invalid.GetValueOrDefault(head.Id) == head.Updated) return null;
        if (await LoadAsync(db, head.Id, cancellationToken) is var (feed, settings))
            return this.Create(feed, settings, head);

        this.invalid[head.Id] = head.Updated;
        return null;
    }

    private async Task CompleteAsync(FeedRuntime runtime, FeedWorkflow workflow, Guid requestId)
    {
        string result = await runtime.Runner.RunAsync(workflow)
            ? WorkflowRequest.Completed
            : runtime.Stop.IsCancellationRequested
                ? "Cancelled, the feed stopped."
                : "Failed, see the Video server log.";
        try
        {
            await using DatabaseContext db = await factory.CreateDbContextAsync();
            await db.WorkflowRequests.Where(r => r.Id == requestId).ExecuteUpdateAsync(r => r.SetProperty(x => x.Result, result));
        }
        catch (Exception exception)
        {
            Log.Warning(exception, "Could not record the result of workflow {Workflow}", workflow.Name);
        }
    }

    private FeedRuntime Create(Feed feed, FeedSettings settings, FeedHead head)
    {
        ILogger feedLogger =
            Serilog.Log.ForContext(Constants.SourceContextPropertyName, $"Constellation.Server.Video.Feed[{feed.Name}]");
        FeedContext context = new(feed.Id, feed.Name, settings, FeedState.FromJson(feed.State))
        {
            LastCue = feed.LastCue,
        };
        TransportStreamBroadcaster broadcaster = new(context, feedLogger);
        ExecDispatcher dispatcher = new(context, hubContext, connections, feedLogger);
        CancellationTokenSource stop = new();
        WorkflowRunner runner = new(context, broadcaster, dispatcher, feedLogger, stop.Token);
        return new FeedRuntime(context, broadcaster, runner, feedLogger, stop)
        {
            Updated          = head.Updated,
            RestartRequested = head.RestartRequested,
        };
    }

    private async Task ReconcileAsync(DatabaseContext db, FeedHead head, CancellationToken cancellationToken)
    {
        bool created = !this.runtimes.TryGetValue(head.Id, out FeedRuntime? runtime);
        runtime = runtime is null
            ? await this.AddAsync(db, head, cancellationToken)
            : await this.RefreshAsync(db, runtime, head, cancellationToken);
        if (runtime is null) return;

        if (created || runtime.AutomationUpdated != head.AutomationUpdated)
        {
            runtime.Context.SetAutomation(await LoadAutomationAsync(db, head.Id, cancellationToken));
            runtime.AutomationUpdated = head.AutomationUpdated;
        }

        if (created) this.Start(runtime);
    }

    private async Task<FeedRuntime?> RefreshAsync
        (DatabaseContext db, FeedRuntime runtime, FeedHead head, CancellationToken cancellationToken)
    {
        if (runtime.Updated != head.Updated)
        {
            if (await LoadAsync(db, head.Id, cancellationToken) is not var (feed, settings))
            {
                this.invalid[head.Id] = head.Updated;
                await this.StopAsync(runtime);
                return null;
            }

            Log.Information("Feed {Feed} settings changed, restarting its pipeline", feed.Name);
            runtime.Context.Update(feed.Name, settings);
        }
        else if (runtime.RestartRequested != head.RestartRequested)
        {
            Log.Information("Feed {Feed} restart requested", runtime.Context.Name);
            runtime.Context.Restart();
        }

        (runtime.Updated, runtime.RestartRequested) = (head.Updated, head.RestartRequested);
        return runtime;
    }

    private void Start(FeedRuntime runtime)
    {
        FeedContext context = runtime.Context;
        CancellationToken stop = runtime.Stop.Token;
        FeedPipeline pipeline = new(context, this.ffmpegPath, runtime.Broadcaster, runtime.Runner, runtime.Logger);
        WorkflowScheduler scheduler = new(context, runtime.Runner, runtime.Logger);
        runtime.Run = Task.WhenAll(
            Task.Run(() => GuardAsync(pipeline.RunAsync, context, stop), stop),
            Task.Run(() => GuardAsync(scheduler.RunAsync, context, stop), stop));

        this.runtimes[context.Id] = runtime;
        Log.Information("Feed {Feed} started", context.Name);
    }

    private async Task StopAsync(FeedRuntime runtime)
    {
        if (!this.runtimes.TryRemove(KeyValuePair.Create(runtime.Context.Id, runtime))) return;

        await runtime.Stop.CancelAsync();
        await runtime.Run.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        runtime.Broadcaster.Complete();
        runtime.Stop.Dispose();
        try
        {
            Directory.Delete(AssetDirectory(runtime.Context.Id), true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        { }

        Log.Information("Feed {Feed} stopped", runtime.Context.Name);
    }

    private static string AssetDirectory(Guid id) => Path.Combine(Path.GetTempPath(), "constellation-feeds", id.ToString("N"));

    private static async Task GuardAsync(Func<CancellationToken, Task> run, FeedContext context, CancellationToken stop)
    {
        try
        {
            await run(stop);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        { }
        catch (Exception exception)
        {
            Log.Error(exception, "Feed {Feed} failed", context.Name);
        }
    }

    private static async Task<(Feed Feed, FeedSettings Settings)?> LoadAsync
        (DatabaseContext db, Guid id, CancellationToken cancellationToken)
    {
        if (await db.Feeds.AsNoTracking()
                .Include(f => f.Assets.Where(a => a.Kind == FeedAssetKind.CueReference))
                .FirstOrDefaultAsync(f => f.Id == id, cancellationToken)
            is not { } feed) return null;

        FeedSettings settings;
        try
        {
            settings = FeedSettings.FromJson(feed.Settings);
            (string fileName, byte[] content) = feed.Assets is [{ } reference]
                ? (reference.FileName, reference.Content)
                : (BuiltInCueReference.Name, BuiltInCueReference.Content);
            settings.CueDetection.Reference = await WriteAssetAsync(AssetDirectory(id), fileName, content, cancellationToken);
            if (settings.Error() is { } error) throw new InvalidDataException(error);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Log.Error(exception, "Feed {Feed} has invalid settings and will not run until they are fixed", feed.Name);
            string? status = Truncate($"Invalid settings: {exception.Message}");
            await db.Feeds.Where(f => f.Id == id)
                .ExecuteUpdateAsync(f => f.SetProperty(x => x.Status, status), cancellationToken);
            return null;
        }

        return (feed, settings);
    }

    private static async Task<FeedAutomation> LoadAutomationAsync
        (DatabaseContext db, Guid id, CancellationToken cancellationToken)
    {
        List<FeedWorkflow> workflows = await db.FeedWorkflows.AsNoTracking()
            .Include(w => w.Steps.OrderBy(step => step.Order))
            .Where(w => w.FeedId == id)
            .OrderBy(w => w.Order)
            .ToListAsync(cancellationToken);
        Dictionary<string, string> variables = await db.FeedVariables.AsNoTracking()
            .Where(v => v.FeedId == id)
            .ToDictionaryAsync(v => v.Name, v => v.Value, cancellationToken);
        List<FeedAsset> uploads = await db.FeedAssets.AsNoTracking()
            .Where(a => a.FeedId == id && a.Kind == FeedAssetKind.Overlay)
            .ToListAsync(cancellationToken);

        string directory = AssetDirectory(id);
        Dictionary<string, string> overlays = [];
        foreach ((string name, byte[] content) in BuiltInOverlays.Images.Concat(uploads.Select(a =>
                     KeyValuePair.Create(a.FileName, a.Content))))
            overlays[name] = await WriteAssetAsync(directory, name, content, cancellationToken);

        return new FeedAutomation(workflows, variables, overlays);
    }

    private static string? Truncate(string? status) => status?.Length > Feed.MaxStatusLength
        ? status[..Feed.MaxStatusLength]
        : status;

    private static async Task<string> WriteAssetAsync
        (string directory, string fileName, byte[] content, CancellationToken cancellationToken)
    {
        string path = Path.Combine(directory,
            $"{Convert.ToHexString(SHA256.HashData(content))[..32]}{Path.GetExtension(fileName)}");
        if (File.Exists(path)) return path;

        Directory.CreateDirectory(directory);
        string partial = $"{path}.{Guid.NewGuid():N}.tmp";
        await File.WriteAllBytesAsync(partial, content, cancellationToken);
        File.Move(partial, path, true);
        return path;
    }

    private sealed record FeedHead
        (Guid Id, DateTimeOffset Updated, DateTimeOffset AutomationUpdated, DateTimeOffset? RestartRequested);
}
