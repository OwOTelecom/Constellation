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
using Constellation.Core.Database;
using Constellation.Core.Database.Entities;
using Constellation.Core.Shared;
using Constellation.Server.SCMT.Archives;
using Constellation.Server.SCMT.Hubs;
using Constellation.Server.SCMT.Models;
using Microsoft.EntityFrameworkCore;

namespace Constellation.Server.SCMT.Services;

/// <summary>
///     Manages Stars and delivers configs, bundles and data to them.
/// </summary>
public sealed class StarService
{
    private static readonly ILogger Log = Serilog.Log.ForContext<StarService>();

    private readonly ConfigService configs;
    private readonly IConfiguration configuration;
    private readonly IDbContextFactory<DatabaseContext> factory;
    private readonly ConcurrentDictionary<Guid, SemaphoreSlim> gates = new();
    private readonly StarLink link;

    /// <summary>
    ///     Raised when a Star or its live state changes.
    /// </summary>
    public event Action? Changed;

    /// <summary>
    ///     Subscribes to config changes and Star connections.
    /// </summary>
    /// <param name="factory">Creates database contexts.</param>
    /// <param name="link">The link to connected Stars.</param>
    /// <param name="configs">The service that supplies headend configs.</param>
    /// <param name="configuration">The configuration that holds the Discord webhook.</param>
    public StarService
    (
        IDbContextFactory<DatabaseContext> factory,
        StarLink link,
        ConfigService configs,
        IConfiguration configuration
    )
    {
        (this.factory, this.link, this.configs, this.configuration) = (factory, link, configs, configuration);
        configs.Changed += () => _ = this.RefreshHeadendNamesAsync();
        link.Changed += () => this.Changed?.Invoke();
        link.Connected += id => _ = this.DeliverPendingConfigAsync(id);
        link.Disconnected += (id, lastUpdate) => _ = this.SaveLastUpdateAsync(id, lastUpdate);
    }

    /// <summary>
    ///     Adds a Star with a newly generated key.
    /// </summary>
    /// <param name="name">The Star name.</param>
    /// <param name="model">The Star model.</param>
    /// <param name="configId">The headend ID of its config.</param>
    /// <returns>The added Star.</returns>
    public async Task<Star> AddStarAsync(string name, StarModel model, string configId)
    {
        Star star = new()
        {
            Name        = name,
            Model       = model,
            Key         = HubAuth.NewKey(),
            HeadendName = await this.HeadendNameAsync(configId),
            Settings = new StarSettings
            {
                ConfigId = configId,
            },
        };
        await using (DatabaseContext db = await this.factory.CreateDbContextAsync())
        {
            db.Stars.Add(star);
            await db.SaveChangesAsync();
        }

        this.Changed?.Invoke();
        return star;
    }

    /// <summary>
    ///     Delivers the decoder config to a Star and restarts its pipeline.
    /// </summary>
    /// <param name="id">The Star ID.</param>
    /// <returns>The outcome of the first failed step, or of the restart.</returns>
    /// <exception cref="KeyNotFoundException">The Star does not exist.</exception>
    public Task<ExecOutcome> ApplyDecoderAsync(Guid id) => this.ApplyPipelineAsync(id, false);

    /// <summary>
    ///     Delivers the decoder and encoder configs to a Star and restarts its pipeline.
    /// </summary>
    /// <param name="id">The Star ID.</param>
    /// <returns>The outcome of the first failed step, or of the restart.</returns>
    /// <exception cref="KeyNotFoundException">The Star does not exist.</exception>
    public Task<ExecOutcome> ApplyEncoderAsync(Guid id) => this.ApplyPipelineAsync(id, true);

    /// <summary>
    ///     Deletes a Star and closes its connection.
    /// </summary>
    /// <param name="id">The Star ID.</param>
    /// <returns>A task that completes when the Star is deleted.</returns>
    public async Task DeleteStarAsync(Guid id)
    {
        await using (DatabaseContext db = await this.factory.CreateDbContextAsync())
        {
            await db.Stars.Where(s => s.Id == id).ExecuteDeleteAsync();
            await db.NotifyChangedAsync();
        }

        this.gates.TryRemove(id, out _);
        this.link.Drop(id);
        this.Changed?.Invoke();
    }

    /// <summary>
    ///     Uploads a StarBundle to a Star and stages it.
    /// </summary>
    /// <param name="id">The Star ID.</param>
    /// <param name="fileName">The bundle file name on the Star.</param>
    /// <param name="path">The local path of the bundle.</param>
    /// <param name="apply">Whether to run the apply job after staging.</param>
    /// <param name="restart">Whether to restart the I2 service at the end.</param>
    /// <param name="progress">Receives the total bytes sent so far.</param>
    /// <param name="cancellationToken">Cancels the upload.</param>
    /// <returns>Success, or the outcome of the first failed step.</returns>
    /// <exception cref="KeyNotFoundException">The Star does not exist.</exception>
    public Task<ExecOutcome> DeliverBundleAsync
    (
        Guid id,
        string fileName,
        string path,
        bool apply,
        bool restart,
        IProgress<long>? progress,
        CancellationToken cancellationToken
    ) => this.ExclusiveAsync(id, async () =>
    {
        Star star = await this.RequireAsync(id);
        if (!star.Connected) return new ExecOutcome(false, Error: $"{star.Name} isn't connected.");

        await using (FileStream content = new(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920,
                         FileOptions.Asynchronous))
        {
            TransferResult upload = await this.link.SendFileAsync(id, star.Key, fileName, content.Length, content, progress,
                cancellationToken);
            if (!upload.Success) return new ExecOutcome(false, Error: $"{fileName} could not be uploaded: {upload.Error}");
        }

        List<(string Job, Dictionary<string, string?> Values, bool Async)> jobs =
        [
            ("Stage StarBundle", new Dictionary<string, string?>
            {
                [I2JobCatalog.FileParam] = fileName,
            }, true),
        ];
        if (apply) jobs.Add(("Apply StarBundle", [], false));
        if (restart) jobs.Add(("Restart I2 Service", [], false));
        foreach ((string job, Dictionary<string, string?> values, bool async) in jobs)
        {
            ExecOutcome outcome = await this.ExecAsync(star, I2JobCatalog.Command(job, values), async);
            if (!outcome.Success)
                return outcome with
                {
                    Error = $"{job} failed: {outcome.Error ?? outcome.Output}",
                };
        }

        return new ExecOutcome(true);
    });

    /// <summary>
    ///     Runs a command on a Star.
    /// </summary>
    /// <param name="id">The Star ID.</param>
    /// <param name="command">The command to run.</param>
    /// <param name="async">Whether to send the command in asynchronous mode.</param>
    /// <returns>The outcome of the command.</returns>
    /// <exception cref="KeyNotFoundException">The Star does not exist.</exception>
    public async Task<ExecOutcome> ExecAsync
        (Guid id, string command, bool async = false) => await this.ExecAsync(await this.RequireAsync(id), command, async);

    /// <summary>
    ///     Gets a Star with its live state.
    /// </summary>
    /// <param name="id">The Star ID.</param>
    /// <returns>The Star, or <see langword="null" /> when it does not exist.</returns>
    public async Task<Star?> GetStarAsync(Guid id)
    {
        await using DatabaseContext db = await this.factory.CreateDbContextAsync();
        Star? star = await db.Stars.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (star is not null) this.AddLiveState(star);
        return star;
    }

    /// <summary>
    ///     Gets all Stars with their live state.
    /// </summary>
    /// <returns>The Stars, ordered by name.</returns>
    public async Task<IReadOnlyList<Star>> GetStarsAsync()
    {
        await using DatabaseContext db = await this.factory.CreateDbContextAsync();
        List<Star> stars = await db.Stars.AsNoTracking().OrderBy(s => s.Name).ToListAsync();
        stars.ForEach(this.AddLiveState);
        return stars;
    }

    /// <summary>
    ///     Delivers a Star's current config again.
    /// </summary>
    /// <param name="id">The Star ID.</param>
    /// <returns>Whether the config was delivered or queued.</returns>
    /// <exception cref="KeyNotFoundException">The Star does not exist.</exception>
    /// <exception cref="InvalidOperationException">The config is unusable or its delivery failed.</exception>
    public Task<ConfigDelivery> RedeliverConfigAsync
        (Guid id) => this.ChangeConfigAsync(id, star => (star.Settings, star.RemovedFromService));

    /// <summary>
    ///     Updates the headend names of all Stars from their configs.
    /// </summary>
    /// <returns>A task that completes when the names are saved. Failures are logged.</returns>
    public async Task RefreshHeadendNamesAsync()
    {
        try
        {
            bool changed;
            await using (DatabaseContext db = await this.factory.CreateDbContextAsync())
            {
                foreach (Star star in await db.Stars.ToListAsync())
                    star.HeadendName = await this.HeadendNameAsync(star.Settings.ConfigId);
                changed = await db.SaveChangesAsync() > 0;
                if (changed) await db.NotifyChangedAsync();
            }

            if (changed) this.Changed?.Invoke();
        }
        catch (Exception exception)
        {
            Log.Error(exception, "Could not refresh the headend names of the Stars");
        }
    }

    /// <summary>
    ///     Replaces a Star's key and closes its connection.
    /// </summary>
    /// <param name="id">The Star ID.</param>
    /// <returns>A task that completes when the key is saved.</returns>
    /// <exception cref="KeyNotFoundException">The Star does not exist.</exception>
    public async Task RegenerateKeyAsync(Guid id)
    {
        await this.UpdateStarAsync(id, s => s.Key = HubAuth.NewKey());
        this.link.Drop(id);
    }

    /// <summary>
    ///     Switches a Star between its main and Remove from Service configs.
    /// </summary>
    /// <param name="id">The Star ID.</param>
    /// <param name="removed">Whether to remove the Star from service.</param>
    /// <returns>Whether the config was delivered or queued.</returns>
    /// <exception cref="KeyNotFoundException">The Star does not exist.</exception>
    /// <exception cref="InvalidOperationException">The config is unusable or its delivery failed.</exception>
    public Task<ConfigDelivery> SetRemovedFromServiceAsync
        (Guid id, bool removed) => this.ChangeConfigAsync(id, star => (star.Settings, removed));

    /// <summary>
    ///     Changes a Star's settings and delivers the resulting config.
    /// </summary>
    /// <param name="id">The Star ID.</param>
    /// <param name="settings">The new settings.</param>
    /// <returns>Whether the config was delivered, queued or unchanged.</returns>
    /// <exception cref="KeyNotFoundException">The Star does not exist.</exception>
    /// <exception cref="InvalidOperationException">The config is unusable or its delivery failed.</exception>
    public Task<ConfigDelivery> SetSettingsAsync(Guid id, StarSettings settings) => this.ChangeConfigAsync(id,
        star => star.Settings == settings && !star.ConfigPending
            ? null
            : (settings, star.RemovedFromService));

    /// <summary>
    ///     Uploads a data file to a Star and runs the job that stores it.
    /// </summary>
    /// <param name="id">The Star ID.</param>
    /// <param name="fileName">The file name on the Star.</param>
    /// <param name="content">The file content.</param>
    /// <param name="priority">Whether to use the job's second work request instead of its first.</param>
    /// <param name="cancellationToken">Cancels the upload.</param>
    /// <returns>The outcome of the upload or job.</returns>
    /// <exception cref="KeyNotFoundException">The Star does not exist.</exception>
    public Task<ExecOutcome> StoreDataAsync
    (
        Guid id,
        string fileName,
        byte[] content,
        bool priority,
        CancellationToken cancellationToken
    ) => this.ExclusiveAsync(id, async () =>
    {
        Star star = await this.RequireAsync(id);
        using MemoryStream stream = new(content, false);
        TransferResult upload = await this.link.SendFileAsync(id, star.Key, fileName, content.Length, stream,
            cancellationToken: cancellationToken);
        if (!upload.Success) return new ExecOutcome(false, Error: $"{fileName} could not be uploaded: {upload.Error}");

        string command = I2JobCatalog.BuildCommand(I2JobCatalog.Job("Store Data")
            .WorkRequests[priority
                ? 1
                : 0], new Dictionary<string, string?>
        {
            [I2JobCatalog.FileParam] = fileName,
        });
        return await this.ExecAsync(star, command, true);
    });

    /// <summary>
    ///     Updates a stored Star and refreshes its headend name.
    /// </summary>
    /// <param name="id">The Star ID.</param>
    /// <param name="update">Applies the changes to the Star.</param>
    /// <returns>A task that completes when the Star is saved.</returns>
    /// <exception cref="KeyNotFoundException">The Star does not exist.</exception>
    public async Task UpdateStarAsync(Guid id, Action<Star> update)
    {
        await using (DatabaseContext db = await this.factory.CreateDbContextAsync())
        {
            Star star = await db.Stars.FirstOrDefaultAsync(s => s.Id == id) ??
                        throw new KeyNotFoundException($"Star {id} not found.");
            update(star);
            star.HeadendName = await this.HeadendNameAsync(star.Settings.ConfigId);
            await db.SaveChangesAsync();
            await db.NotifyChangedAsync();
        }

        this.Changed?.Invoke();
    }

    /// <summary>
    ///     Uploads a file to a Star.
    /// </summary>
    /// <param name="id">The Star ID.</param>
    /// <param name="fileName">The file name on the Star.</param>
    /// <param name="size">The exact content size, in bytes.</param>
    /// <param name="content">The content to send.</param>
    /// <param name="progress">Receives the total bytes sent so far.</param>
    /// <param name="cancellationToken">Cancels the upload.</param>
    /// <returns>The transfer result.</returns>
    /// <exception cref="KeyNotFoundException">The Star does not exist.</exception>
    public async Task<TransferResult> UploadAsync
    (
        Guid id,
        string fileName,
        long size,
        Stream content,
        IProgress<long>? progress,
        CancellationToken cancellationToken
    ) => await this.link.SendFileAsync(id, (await this.RequireAsync(id)).Key, fileName, size, content, progress,
        cancellationToken);

    private void AddLiveState(Star star)
    {
        if (this.link.Get(star.Id) is not { } live) return;

        (star.Connected, star.Processes, star.LastUpdate) = (true, live.Processes, live.LastUpdate);
    }

    private Task<ExecOutcome> ApplyPipelineAsync(Guid id, bool encoder) => this.ExclusiveAsync(id, async () =>
    {
        Star star = await this.RequireAsync(id);
        List<(string Job, string File, string Config)> files =
            [("Set Pipeline Decoder Config", "ScmtPipelineDecoder.xml", star.Decoder.ToConfig(star.Encoder.Format))];
        if (encoder) files.Add(("Set Pipeline Encoder Config", "ScmtPipelineEncoder.xml", star.Encoder.ToConfig()));
        foreach ((string job, string file, string config) in files)
        {
            byte[] content = PipelineConfig.Encode(config);
            using MemoryStream stream = new(content, false);
            TransferResult upload = await this.link.SendFileAsync(id, star.Key, file, content.Length, stream);
            if (!upload.Success) return new ExecOutcome(false, Error: $"{file} could not be uploaded: {upload.Error}");

            ExecOutcome outcome = await this.ExecAsync(star, I2JobCatalog.Command(job, new Dictionary<string, string?>
            {
                [I2JobCatalog.FileParam] = file,
            }));
            if (!outcome.Success) return outcome;
        }

        return await this.ExecAsync(star, I2JobCatalog.Command("Restart Process", new Dictionary<string, string?>
        {
            ["ProcessName"] = "I2jPipeline",
        }));
    });

    private Task<ConfigDelivery> ChangeConfigAsync
        (Guid id, Func<Star, (StarSettings Settings, bool Removed)?> change) => this.ExclusiveAsync(id, async () =>
    {
        Star star = await this.RequireAsync(id);
        if (change(star) is not var (settings, removed)) return ConfigDelivery.Unchanged;

        IReadOnlyList<(string, string)> files = await this.ConfigFilesAsync(settings, removed);
        ConfigDelivery delivery = star.Connected
            ? ConfigDelivery.Delivered
            : ConfigDelivery.Queued;
        if (delivery == ConfigDelivery.Delivered) await this.DeliverConfigAsync(star, files);

        await this.UpdateStarAsync(id, s =>
        {
            s.Settings = settings with
                { };
            s.RemovedFromService = removed;
            s.ConfigPending      = delivery == ConfigDelivery.Queued;
        });
        return delivery;
    });

    private async Task<IReadOnlyList<(string, string)>> ConfigFilesAsync(StarSettings settings, bool removed)
    {
        string configId = settings.ConfigId;
        Config config = await this.configs.GetConfigAsync(configId) ??
                        throw new InvalidOperationException($"Config {configId} does not exist.");
        ConfigProfile profile = (removed
                                    ? config.R
                                    : config.Main) ??
                                throw new InvalidOperationException($"Config {configId} has no Remove from Service (R) config.");

        List<(string, string)> files = [];
        if (profile.Items is { } items)
            files.Add((@"Config\MachineProductCfg.xml",
                HeadendArchive.WriteMachineProduct(items.Select(i => (i.Key, i.Value)), profile.ItemsCrLf)));
        if (profile.StarFlags is { } flags)
            files.Add((@"Config\StarFlags.xml", HeadendArchive.WriteStarFlags(flags, profile.StarFlagsCrLf)));
        if (config.BackChannel is { Length: > 0 } backChannel) files.Add((@"Config\BackChannelConfig.xml", backChannel));
        files.AddRange(config.Products.Select(product => ($@"Products\{product.Key.Replace('/', '\\')}.xml", product.Value)));
        if (settings.CrawlConfigId is { Length: > 0 } crawlId)
            files.Add((@"Events\AffiliateAds.xml",
                (await this.configs.GetConfigAsync(crawlId))?.AffiliateAds ??
                throw new InvalidOperationException($"Config {crawlId} has no crawls.")));
        return files.Count == 0
            ? throw new InvalidOperationException($"Config {configId} has no files to deliver.")
            : files;
    }

    private async Task DeliverConfigAsync(Star star, IReadOnlyList<(string, string)> files)
    {
        (string fileName, byte[] bundle) = StarBundle.Build(files, DateTimeOffset.UtcNow);
        using MemoryStream content = new(bundle, false);
        TransferResult transfer = await this.link.SendFileAsync(star.Id, star.Key, fileName, bundle.Length, content);
        if (!transfer.Success) throw new InvalidOperationException($"The StarBundle could not be delivered: {transfer.Error}");

        await this.RequireExecAsync(star, "Stage StarBundle", new Dictionary<string, string?>
        {
            [I2JobCatalog.FileParam] = fileName,
        });
        await this.RequireExecAsync(star, "Apply StarBundle", []);
        await this.RequireExecAsync(star, "Restart I2 Service", []);
    }

    private async Task DeliverPendingConfigAsync(Guid id)
    {
        try
        {
            await this.ExclusiveAsync(id, async () =>
            {
                if (await this.GetStarAsync(id) is not { ConfigPending: true, Connected: true } star)
                    return ConfigDelivery.Unchanged;

                await this.DeliverConfigAsync(star, await this.ConfigFilesAsync(star.Settings, star.RemovedFromService));
                await this.UpdateStarAsync(id, s => s.ConfigPending = false);
                Log.Information("Delivered queued config {ConfigId} to Star {StarId}", star.Settings.ConfigId, id);
                return ConfigDelivery.Delivered;
            });
        }
        catch (Exception exception)
        {
            Log.Error(exception, "Could not deliver the queued config to Star {StarId}, it stays queued", id);
        }
    }

    private async Task<T> ExclusiveAsync<T>(Guid id, Func<Task<T>> action)
    {
        SemaphoreSlim gate = this.gates.GetOrAdd(id, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync();
        try
        {
            return await action();
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<ExecOutcome> ExecAsync(Star star, string command, bool async = false)
    {
        ExecResult result = await this.link.ExecAsync(star.Id, star.Key, command, async);
        DiscordWebhook.Post(this.configuration[nameof(DiscordWebhook)], star.WebhookLabel, result.Command ?? command);
        return ToOutcome(result);
    }

    private async Task<string> HeadendNameAsync(string configId) =>
        (await this.configs.GetSummaryAsync(configId))?.Name is { Length: > 0 and <= 128 } name
            ? name
            : "";

    private async Task<Star> RequireAsync
        (Guid id) => await this.GetStarAsync(id) ?? throw new KeyNotFoundException($"Star {id} not found.");

    private async Task RequireExecAsync(Star star, string jobName, Dictionary<string, string?> values)
    {
        ExecOutcome outcome = await this.ExecAsync(star, I2JobCatalog.Command(jobName, values));
        if (!outcome.Success) throw new InvalidOperationException($"{jobName} failed: {outcome.Error ?? outcome.Output}");
    }

    private async Task SaveLastUpdateAsync(Guid id, DateTimeOffset lastUpdate)
    {
        try
        {
            await using DatabaseContext db = await this.factory.CreateDbContextAsync();
            await db.Stars.Where(s => s.Id == id).ExecuteUpdateAsync(s => s.SetProperty(star => star.LastUpdate, lastUpdate));
        }
        catch (Exception exception)
        {
            Log.Error(exception, "Could not save the last update time of Star {StarId}", id);
        }
    }

    private static ExecOutcome ToOutcome(ExecResult result) => new(result.Success, result.StandardOutput,
        result.Error ??
        (result.StandardError is { Length: > 0 } standardError
            ? standardError
            : result.Success
                ? null
                : $"exec.exe exited with code {result.ExitCode}."));
}
