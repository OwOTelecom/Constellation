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

using System.Diagnostics;
using System.IO.Compression;
using System.Xml;
using Constellation.Core.Database;
using Constellation.Core.Database.Entities;
using Constellation.Server.SCMT.Archives;
using Constellation.Server.SCMT.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Constellation.Server.SCMT.Services;

/// <summary>
///     Stores headend configs and keeps them in memory for searching.
/// </summary>
public sealed class ConfigService
{
    private static readonly ILogger Log = Serilog.Log.ForContext<ConfigService>();

    private readonly SortedDictionary<string, Stored> configs = new(StringComparer.Ordinal);
    private readonly IDbContextFactory<DatabaseContext> factory;
    private readonly Lock gate = new();
    private readonly Dictionary<string, string[]> keySets = [];
    private readonly Task ready;
    private readonly SemaphoreSlim writes = new(1, 1);

    private string[] templateKeys = [];

    /// <summary>
    ///     Raised when configs are saved, imported or deleted.
    /// </summary>
    public event Action? Changed;

    /// <summary>
    ///     Starts loading the stored configs in the background.
    /// </summary>
    /// <param name="factory">Creates database contexts.</param>
    /// <param name="configuration">The configuration that can name a startup archive.</param>
    /// <param name="environment">The environment whose content root anchors a relative archive path.</param>
    /// <remarks>The startup archive is only imported when the database has no configs.</remarks>
    public ConfigService
    (
        IDbContextFactory<DatabaseContext> factory,
        IConfiguration configuration,
        IHostEnvironment environment
    )
    {
        this.factory = factory;
        string? archivePath = configuration["ConfigArchive:Path"] is { Length: > 0 } path
            ? Path.Combine(environment.ContentRootPath, path)
            : null;
        this.ready = Task.Run(() => this.LoadAsync(archivePath));
    }

    /// <summary>
    ///     Deletes a config that no Star uses.
    /// </summary>
    /// <param name="id">The headend ID.</param>
    /// <returns>A task that completes when the config is deleted.</returns>
    /// <exception cref="InvalidOperationException">A Star uses the config or its crawls.</exception>
    public async Task DeleteConfigAsync(string id)
    {
        await this.WriteAsync(async () =>
        {
            await using DatabaseContext db = await this.factory.CreateDbContextAsync();
            if (await db.Stars.Where(s => s.Settings.ConfigId == id || s.Settings.CrawlConfigId == id)
                    .OrderBy(s => s.Name)
                    .Select(s => s.Name)
                    .FirstOrDefaultAsync() is { } name)
                throw new InvalidOperationException($"Config {id} is in use by {name}.");

            await db.HeadendConfigs.Where(c => c.Id == id).ExecuteDeleteAsync();
            lock (this.gate)
            {
                this.configs.Remove(id);
            }
        });
    }

    /// <summary>
    ///     Writes configs to a ZIP in the headend archive layout.
    /// </summary>
    /// <param name="output">The stream to write to, which is left open.</param>
    /// <param name="ids">The headend IDs to export, or <see langword="null" /> for all. Unknown IDs are ignored.</param>
    /// <param name="cancellationToken">Cancels the export.</param>
    /// <returns>A task that completes when the ZIP is written.</returns>
    public async Task ExportArchiveAsync(Stream output, IReadOnlyCollection<string>? ids, CancellationToken cancellationToken)
    {
        await this.ready;
        List<(string Id, Stored Config)> selected;
        lock (this.gate)
        {
            selected = ids is null
                ? this.configs.Select(kv => (kv.Key, kv.Value)).ToList()
                : ids.Where(this.configs.ContainsKey).Select(id => (id, this.configs[id])).ToList();
        }

        await using ZipArchive zip = new(output, ZipArchiveMode.Create, true);
        foreach ((string id, Stored config) in selected)
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach ((HeadendFile file, string text) in config.Files(id))
                HeadendArchive.WriteEntry(zip, $"Headend Specific/{HeadendArchive.PathOf(file)}", text);
        }
    }

    /// <summary>
    ///     Gets an editable copy of a config.
    /// </summary>
    /// <param name="id">The headend ID.</param>
    /// <returns>The config, or <see langword="null" /> when it does not exist.</returns>
    public async Task<Config?> GetConfigAsync(string id)
    {
        await this.ready;
        lock (this.gate)
        {
            return this.configs.GetValueOrDefault(id)?.ToConfig(id);
        }
    }

    /// <summary>
    ///     Gets the overview of a config.
    /// </summary>
    /// <param name="id">The headend ID.</param>
    /// <returns>The summary, or <see langword="null" /> when the config does not exist.</returns>
    public async Task<ConfigSummary?> GetSummaryAsync(string id)
    {
        await this.ready;
        lock (this.gate)
        {
            return this.configs.GetValueOrDefault(id)?.Summary;
        }
    }

    /// <summary>
    ///     Imports a headend archive, merging it into the stored configs.
    /// </summary>
    /// <param name="archive">The ZIP to import.</param>
    /// <returns>The numbers of headends and files imported, and the entries skipped.</returns>
    /// <remarks>Files missing from the archive keep their stored version.</remarks>
    public async Task<ConfigImportResult> ImportArchiveAsync(Stream archive)
    {
        ConfigImportResult result = null!;
        await this.WriteAsync(() => Task.Run(async () => result = await this.ImportAsync(archive)));
        return result;
    }

    /// <summary>
    ///     Creates an unsaved config with blank values for the known keys.
    /// </summary>
    /// <param name="id">The headend ID.</param>
    /// <returns>The new config.</returns>
    public async Task<Config> NewConfigAsync(string id)
    {
        await this.ready;
        Config config = new()
        {
            Id = id,
            Main = new ConfigProfile
            {
                StarFlags = [],
            },
        };
        lock (this.gate)
        {
            config.Main.Items =
            [
                .. this.templateKeys.Select(k => new ConfigItem
                {
                    Key = k,
                }),
            ];
        }
        config.Main.Set("HeadendId", id);
        return config;
    }

    /// <summary>
    ///     Saves a config, replacing any stored one with the same ID.
    /// </summary>
    /// <param name="config">The config to save. Its <c>HeadendId</c> item is set to match its ID.</param>
    /// <returns>A task that completes when the config is saved.</returns>
    public async Task SaveConfigAsync(Config config)
    {
        if (config.Main.Items is not null) config.Main.Set("HeadendId", config.Id);
        await this.WriteAsync(() => this.StoreAsync(new Dictionary<string, Stored>
        {
            [config.Id] = Stored.From(config, this.InternKeys, DateTimeOffset.UtcNow),
        }));
    }

    /// <summary>
    ///     Searches configs by the starts of words, such as ID, name, city or state.
    /// </summary>
    /// <param name="query">The words that must all match, or blank for every config.</param>
    /// <param name="skip">The number of matches to skip.</param>
    /// <param name="take">The maximum number of matches to return.</param>
    /// <param name="affiliateAdsOnly">Whether to return only configs with an AffiliateAds file.</param>
    /// <returns>The requested page, ordered by ID with an exact ID match first.</returns>
    public async Task<ConfigPage> SearchAsync(string? query, int skip, int take, bool affiliateAdsOnly = false)
    {
        await this.ready;
        string[] terms = Stored.Words(query ?? "");
        lock (this.gate)
        {
            string[] prefixes = Array.ConvertAll(terms, t => " " + t);
            IEnumerable<Stored> matches = this.configs.Values.Where(Matches);
            if (terms is [{ Length: 6 } id] && this.configs.TryGetValue(id, out Stored? exact) && Matches(exact))
                matches = matches.Where(c => c != exact).Prepend(exact);

            List<ConfigSummary> all = [.. matches.Select(c => c.Summary)];
            return new ConfigPage([.. all.Skip(skip).Take(take)], all.Count);

            bool Matches(Stored c) => (!affiliateAdsOnly || c.AffiliateAds is not null) &&
                                      Array.TrueForAll(prefixes, t => c.Search.Contains(t, StringComparison.Ordinal));
        }
    }

    private async Task<ConfigImportResult> ImportAsync(Stream archive)
    {
        await using ZipArchive zip = new(archive, ZipArchiveMode.Read);
        Dictionary<string, Stored> staged = new(StringComparer.Ordinal);
        List<string> skipped = [];
        int files = 0;

        foreach (ZipArchiveEntry entry in zip.Entries)
        {
            if (entry.FullName.EndsWith('/')) continue;

            if (entry.Length > 4 * 1024 * 1024 || HeadendArchive.Classify(entry.FullName) is not { } file)
            {
                skipped.Add(entry.FullName);
                continue;
            }

            string text = HeadendArchive.ReadText(entry);
            Stored target = staged.TryGetValue(file.Id, out Stored? existing)
                ? existing
                : staged[file.Id] = new Stored();
            target.Apply(file, text, this.InternKeys);
            files++;
        }

        await this.MergeAsync(staged);
        return new ConfigImportResult(staged.Count, files, skipped);
    }

    private string[] InternKeys(IReadOnlyList<string> keys)
    {
        string signature = string.Join('\n', keys);
        lock (this.gate)
        {
            if (this.keySets.TryGetValue(signature, out string[]? shared)) return shared;

            shared                  = [.. keys.Select(string.Intern)];
            this.keySets[signature] = shared;
            if (shared.Length > this.templateKeys.Length) this.templateKeys = shared;
            return shared;
        }
    }

    private async Task LoadAsync(string? archivePath)
    {
        try
        {
            if (await this.LoadStoredAsync()) return;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Could not load the headend configs from the database");
            throw;
        }

        if (archivePath is not null) await this.LoadStartupArchiveAsync(archivePath);
    }

    private async Task LoadStartupArchiveAsync(string path)
    {
        if (!File.Exists(path))
        {
            Log.Warning("Config archive {Path} not found, starting with no configs", path);
            return;
        }

        try
        {
            Stopwatch timer = Stopwatch.StartNew();
            await using FileStream stream = File.OpenRead(path);
            ConfigImportResult result = await this.ImportAsync(stream);
            Log.Information("Imported {Headends} headend configs ({Files} files) from {Path} in {Elapsed} ms",
                result.Headends, result.Files, path, timer.ElapsedMilliseconds);
            foreach (string skipped in result.Skipped)
                Log.Warning("Skipping archive entry {Entry}: unrecognised or too large", skipped);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Could not load config archive {Path}", path);
        }
    }

    private async Task<bool> LoadStoredAsync()
    {
        Stopwatch timer = Stopwatch.StartNew();
        bool any = false;
        await using DatabaseContext db = await this.factory.CreateDbContextAsync();
        await foreach (HeadendConfig config in db.HeadendConfigs.AsNoTracking().Include(c => c.Files).AsAsyncEnumerable())
        {
            any = true;
            try
            {
                Stored stored = Stored.From(config, this.InternKeys);
                lock (this.gate)
                {
                    this.configs[config.Id] = stored;
                }
            }
            catch (XmlException ex)
            {
                Log.Error(ex, "Skipping stored config {ConfigId}: invalid XML", config.Id);
            }
        }

        if (any)
            Log.Information("Loaded {Headends} headend configs from the database in {Elapsed} ms", this.configs.Count,
                timer.ElapsedMilliseconds);
        return any;
    }

    private Task MergeAsync(Dictionary<string, Stored> staged)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        Dictionary<string, Stored> merged = new(StringComparer.Ordinal);
        lock (this.gate)
        {
            foreach ((string id, Stored incoming) in staged)
                merged[id] = this.configs.TryGetValue(id, out Stored? current)
                    ? current.MergedWith(incoming, id, now)
                    : incoming.Finish(id, now);
        }

        return this.StoreAsync(merged);
    }

    private async Task StoreAsync(IReadOnlyDictionary<string, Stored> changed)
    {
        await using (DatabaseContext db = await this.factory.CreateDbContextAsync())
        {
            await using IDbContextTransaction transaction = await db.Database.BeginTransactionAsync();
            foreach (KeyValuePair<string, Stored>[] batch in changed.Chunk(250))
            {
                string[] ids = [.. batch.Select(kv => kv.Key)];
                await db.HeadendConfigs.Where(c => ids.Contains(c.Id)).ExecuteDeleteAsync();
                db.HeadendConfigs.AddRange(batch.Select(kv => kv.Value.ToEntity(kv.Key)));
                await db.SaveChangesAsync();
                db.ChangeTracker.Clear();
            }

            await transaction.CommitAsync();
        }

        lock (this.gate)
        {
            foreach ((string id, Stored config) in changed) this.configs[id] = config;
        }
    }

    private async Task WriteAsync(Func<Task> write)
    {
        await this.ready;
        await this.writes.WaitAsync();
        try
        {
            await write();
        }
        finally
        {
            this.writes.Release();
        }

        this.Changed?.Invoke();
    }

    private sealed record StoredItems(string[] Keys, string[] Values, bool CrLf)
    {
        public IEnumerable<(string, string)> Pairs => this.Keys.Zip(this.Values);

        public string? Get(string key) => Array.IndexOf(this.Keys, key) is >= 0 and var i
            ? this.Values[i]
            : null;
    }

    private sealed record StoredFlags(string[] Flags, bool CrLf);

    private sealed class Stored
    {
        public void Apply(HeadendFile file, string text, Func<IReadOnlyList<string>, string[]> internKeys)
        {
            bool crLf = HeadendArchive.IsCrLf(text);
            switch (file.Kind)
            {
                case HeadendFileKind.MachineProduct:
                    List<(string Key, string Value)> items = HeadendArchive.ReadMachineProduct(text);
                    StoredItems parsed = new(internKeys(items.ConvertAll(i => i.Key)),
                        [.. items.Select(i => string.Intern(i.Value))], crLf);
                    (file.R
                        ? ref this.R
                        : ref this.Main) = parsed;
                    break;
                case HeadendFileKind.StarFlags:
                    StoredFlags flags = new([.. HeadendArchive.ReadStarFlags(text).Select(string.Intern)], crLf);
                    (file.R
                        ? ref this.RFlags
                        : ref this.MainFlags) = flags;
                    break;
                case HeadendFileKind.BackChannel: this.BackChannel   = text; break;
                case HeadendFileKind.AffiliateAds: this.AffiliateAds = text; break;
                case HeadendFileKind.Product:
                default:
                    (this.Products ??= new Dictionary<string, string>(StringComparer.Ordinal))[file.ProductPath!] = text; break;
            }
        }

        public IEnumerable<(HeadendFile File, string Text)> Files(string id)
        {
            if (this.Main is { } main)
                yield return (new HeadendFile(HeadendFileKind.MachineProduct, id, false, null),
                    HeadendArchive.WriteMachineProduct(main.Pairs, main.CrLf));
            if (this.R is { } r)
                yield return (new HeadendFile(HeadendFileKind.MachineProduct, id, true, null),
                    HeadendArchive.WriteMachineProduct(r.Pairs, r.CrLf));
            if (this.MainFlags is { } flags)
                yield return (new HeadendFile(HeadendFileKind.StarFlags, id, false, null),
                    HeadendArchive.WriteStarFlags(flags.Flags, flags.CrLf));
            if (this.RFlags is { } rFlags)
                yield return (new HeadendFile(HeadendFileKind.StarFlags, id, true, null),
                    HeadendArchive.WriteStarFlags(rFlags.Flags, rFlags.CrLf));
            if (this.BackChannel is { } backChannel)
                yield return (new HeadendFile(HeadendFileKind.BackChannel, id, false, null), backChannel);
            if (this.AffiliateAds is { } ads) yield return (new HeadendFile(HeadendFileKind.AffiliateAds, id, false, null), ads);
            foreach ((string path, string text) in this.Products ?? [])
                yield return (new HeadendFile(HeadendFileKind.Product, id, false, path), text);
        }

        public Stored Finish(string id, DateTimeOffset updated)
        {
            this.Updated = updated;
            string? platform =
                this.MainFlags?.Flags.FirstOrDefault(f => f.StartsWith("Platform_", StringComparison.Ordinal))?[
                    "Platform_".Length..];
            this.Summary = new ConfigSummary(id, Field("HeadendName"), Field("CityName"), Field("StateCode"), platform,
                this.R is not null, this.AffiliateAds is not null, this.Products?.Count ?? 0);
            this.Search = " " +
                          string.Join(' ',
                              Words(string.Join(' ', id, Field("HeadendName"), Field("CityName"), Field("StateCode"),
                                  Field("ZipCode"), Field("MsoName"), Field("SystemName"), Field("DmaCode"), platform)));
            return this;

            string Field(string key) => this.Main?.Get(key) ?? "";
        }

        public Stored MergedWith(Stored incoming, string id, DateTimeOffset updated) => new Stored
        {
            Main         = incoming.Main ?? this.Main,
            R            = incoming.R ?? this.R,
            MainFlags    = incoming.MainFlags ?? this.MainFlags,
            RFlags       = incoming.RFlags ?? this.RFlags,
            AffiliateAds = incoming.AffiliateAds ?? this.AffiliateAds,
            BackChannel  = incoming.BackChannel ?? this.BackChannel,
            Products     = Merge(this.Products, incoming.Products),
        }.Finish(id, updated);

        public Config ToConfig(string id) => new()
        {
            Id   = id,
            Main = ToProfile(this.Main, this.MainFlags),
            R = this.R is null && this.RFlags is null
                ? null
                : ToProfile(this.R, this.RFlags),
            AffiliateAds = this.AffiliateAds,
            BackChannel  = this.BackChannel,
            Products     = new SortedDictionary<string, string>(this.Products ?? [], StringComparer.Ordinal),
            Updated      = this.Updated,
        };

        public HeadendConfig ToEntity(string id) => new()
        {
            Id      = id,
            Updated = this.Updated,
            Files =
            [
                .. this.Files(id)
                    .Select(f => new HeadendConfigFile
                    {
                        Path    = HeadendArchive.PathOf(f.File),
                        Content = f.Text,
                    }),
            ],
        };

        public static Stored From(HeadendConfig config, Func<IReadOnlyList<string>, string[]> internKeys)
        {
            Stored stored = new();
            foreach (HeadendConfigFile entry in config.Files)
                if (HeadendArchive.Classify(entry.Path) is { } file) stored.Apply(file, entry.Content, internKeys);
                else Log.Warning("Skipping stored file {Path} of config {ConfigId}: unrecognised", entry.Path, config.Id);
            return stored.Finish(config.Id, config.Updated);
        }

        public static Stored From
            (Config config, Func<IReadOnlyList<string>, string[]> internKeys, DateTimeOffset updated) => new Stored
        {
            Main         = ToItems(config.Main, internKeys),
            MainFlags    = ToFlags(config.Main),
            R            = ToItems(config.R, internKeys),
            RFlags       = ToFlags(config.R),
            AffiliateAds = NullIfBlank(config.AffiliateAds),
            BackChannel  = NullIfBlank(config.BackChannel),
            Products = config.Products.Count == 0
                ? null
                : new Dictionary<string, string>(config.Products, StringComparer.Ordinal),
        }.Finish(config.Id, updated);

        public static string[] Words(string text)
        {
            text = text.ToLowerInvariant();
            return string.Create(text.Length, text, (span, lower) =>
                {
                    for (int i = 0; i < lower.Length; i++)
                        span[i] = char.IsLetterOrDigit(lower[i])
                            ? lower[i]
                            : ' ';
                })
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);
        }

        private static Dictionary<string, string>? Merge
            (Dictionary<string, string>? current, Dictionary<string, string>? incoming) => current is null || incoming is null
            ? incoming ?? current
            : new Dictionary<string, string>(current.Where(kv => !incoming.ContainsKey(kv.Key)).Concat(incoming),
                StringComparer.Ordinal);

        private static string? NullIfBlank(string? text) => string.IsNullOrWhiteSpace(text)
            ? null
            : text;

        private static StoredFlags? ToFlags(ConfigProfile? profile) => profile?.StarFlags is null
            ? null
            : new StoredFlags([.. profile.StarFlags.Where(f => f.Length > 0).Select(string.Intern)], profile.StarFlagsCrLf);

        private static StoredItems? ToItems
            (ConfigProfile? profile, Func<IReadOnlyList<string>, string[]> internKeys) => profile?.Items is null
            ? null
            : new StoredItems(internKeys(profile.Items.ConvertAll(i => i.Key)),
                [.. profile.Items.Select(i => string.Intern(i.Value))], profile.ItemsCrLf);

        private static ConfigProfile ToProfile(StoredItems? items, StoredFlags? flags) => new()
        {
            Items = items?.Keys.Zip(items.Values, (k, v) => new ConfigItem
                {
                    Key   = k,
                    Value = v,
                })
                .ToList(),
            ItemsCrLf     = items?.CrLf ?? false,
            StarFlags     = flags?.Flags.ToList(),
            StarFlagsCrLf = flags?.CrLf ?? false,
        };

        // ReSharper disable MemberCanBePrivate.Local
        public string? AffiliateAds, BackChannel;
        public StoredItems? Main, R;
        public StoredFlags? MainFlags, RFlags;
        public Dictionary<string, string>? Products;
        public string Search = "";
        public ConfigSummary Summary = null!;
        public DateTimeOffset Updated;

        // ReSharper restore MemberCanBePrivate.Local
    }
}
