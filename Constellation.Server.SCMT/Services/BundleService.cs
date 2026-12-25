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

using System.Buffers;
using System.Collections.Concurrent;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml;
using Constellation.Server.SCMT.Archives;
using Constellation.Server.SCMT.Models;

namespace Constellation.Server.SCMT.Services;

/// <summary>
///     Stores and edits StarBundle drafts on disk.
/// </summary>
public sealed class BundleService
{
    /// <summary>
    ///     The maximum length of a draft name, in characters.
    /// </summary>
    public const int MaxNameLength = 64;

    private const string IncomingPrefix = ".incoming-";
    private const string ManifestFile = "manifest.xml";
    private const string MetadataFile = "bundle.json";

    /// <summary>
    ///     The characters not allowed in Star file and folder names.
    /// </summary>
    internal static readonly SearchValues<char> InvalidNameChars = SearchValues.Create("<>:\"|?*/\\");

    private static readonly ILogger Log = Serilog.Log.ForContext<BundleService>();

    private readonly ConcurrentDictionary<Guid, Workspace> bundles = new();
    private readonly Task ready;
    private readonly string root;

    /// <summary>
    ///     Raised when a draft is created, deleted or edited.
    /// </summary>
    public event Action? Changed;

    /// <summary>
    ///     Starts loading the stored drafts in the background.
    /// </summary>
    /// <param name="configuration">The configuration that can override the storage folder.</param>
    /// <param name="environment">The environment whose content root anchors a relative folder.</param>
    public BundleService(IConfiguration configuration, IHostEnvironment environment)
    {
        this.root = configuration["StarBundles:Path"] is { Length: > 0 } path
            ? Path.Combine(environment.ContentRootPath, path)
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolderOption.Create), "Constellation", "StarBundles");
        this.ready = Task.Run(this.Load);
    }

    /// <summary>
    ///     Extracts a ZIP into a draft folder, replacing existing files.
    /// </summary>
    /// <param name="id">The draft ID.</param>
    /// <param name="folder">The destination folder on the Star, or an empty string for the top level.</param>
    /// <param name="archive">The ZIP to extract, which is left open.</param>
    /// <param name="cancellationToken">Cancels the extraction.</param>
    /// <returns>The number of files added and the entries skipped.</returns>
    /// <exception cref="KeyNotFoundException">The draft does not exist.</exception>
    public Task<BundleArchiveResult> AddArchiveAsync
        (Guid id, string folder, Stream archive, CancellationToken cancellationToken) => this.EditAsync(id, async workspace =>
    {
        await using ZipArchive zip = new(archive, ZipArchiveMode.Read, true);
        List<string> skipped = [];
        int added = 0;
        long version = CurrentVersion();
        foreach (ZipArchiveEntry entry in zip.Entries)
        {
            if (entry.FullName.EndsWith('/') || entry.FullName.EndsWith('\\')) continue;

            if (NormalizePath(Combine(folder, entry.FullName)) is not { } destination)
            {
                skipped.Add(entry.FullName);
                continue;
            }

            await using Stream content = await entry.OpenAsync(cancellationToken);
            workspace.Put(destination, await workspace.StoreAsync(content, cancellationToken), version);
            added++;
        }

        return new BundleArchiveResult(added, skipped);
    });

    /// <summary>
    ///     Adds files to a draft, replacing those with the same destination.
    /// </summary>
    /// <param name="id">The draft ID.</param>
    /// <param name="uploads">The files to add.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The number of files added.</returns>
    /// <exception cref="KeyNotFoundException">The draft does not exist.</exception>
    /// <exception cref="InvalidOperationException">A destination is not a valid Star path.</exception>
    public Task<int> AddFilesAsync
        (Guid id, IReadOnlyList<BundleUpload> uploads, CancellationToken cancellationToken) => this.EditAsync(id,
        async workspace =>
        {
            long version = CurrentVersion();
            foreach (BundleUpload upload in uploads)
            {
                string destination = RequirePath(upload.Destination);
                await using Stream content = upload.Open();
                workspace.Put(destination, await workspace.StoreAsync(content, cancellationToken), version);
            }

            return uploads.Count;
        });

    /// <summary>
    ///     Builds a draft into a temporary ZIP file with a new version.
    /// </summary>
    /// <param name="id">The draft ID.</param>
    /// <param name="cancellationToken">Cancels the build.</param>
    /// <returns>The bundle file name and the path of the temporary file.</returns>
    /// <exception cref="KeyNotFoundException">The draft does not exist.</exception>
    /// <remarks>The caller must delete the temporary file.</remarks>
    public async Task<(string FileName, string Path)> BuildAsync(Guid id, CancellationToken cancellationToken)
    {
        await this.ready;
        Workspace workspace = this.Require(id);
        string path = Path.Combine(Path.GetTempPath(), $"constellation-bundle-{Guid.NewGuid():N}.zip");
        return await workspace.ExclusiveAsync(async () =>
        {
            try
            {
                StarBundleManifest manifest = workspace.Manifest with
                {
                    Version = CurrentVersion(),
                };

                await using (FileStream output = new(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 81920,
                                 FileOptions.Asynchronous))
                await using (ZipArchive zip = new(output, ZipArchiveMode.Create, true))
                {
                    HashSet<string> written = new(StringComparer.Ordinal);
                    foreach (StarBundleAction action in manifest.Actions)
                    {
                        if (action.Source is not { } source || !written.Add(source)) continue;

                        await using Stream entry =
                            await zip.CreateEntry(source, CompressionLevel.Optimal).OpenAsync(cancellationToken);
                        await using FileStream blob = workspace.OpenBlob(source);
                        await blob.CopyToAsync(entry, cancellationToken);
                    }

                    HeadendArchive.WriteEntry(zip, StarBundleManifest.EntryName, manifest.Write());
                }

                return ($"{manifest.Version}.zip", path);
            }
            catch
            {
                File.Delete(path);
                throw;
            }
        }, cancellationToken);
    }

    /// <summary>
    ///     Creates an empty draft that applies today in UTC.
    /// </summary>
    /// <param name="name">The draft name.</param>
    /// <param name="type">The bundle type.</param>
    /// <returns>The ID of the new draft.</returns>
    /// <exception cref="InvalidOperationException">The name is empty or too long.</exception>
    public async Task<Guid> CreateAsync(string name, StarBundleType type)
    {
        await this.ready;
        DateTimeOffset now = DateTimeOffset.UtcNow;
        Workspace workspace = Workspace.Create(this.NewDirectory(out Guid id), id,
            new Metadata(RequireName(name), now, now, null));
        workspace.Manifest = new StarBundleManifest
        {
            ApplyDate = DateOnly.FromDateTime(now.UtcDateTime),
            Type      = type,
        };
        workspace.Save(now);
        this.bundles[id] = workspace;
        this.Changed?.Invoke();
        return id;
    }

    /// <summary>
    ///     Deletes a draft and its files, if it exists.
    /// </summary>
    /// <param name="id">The draft ID.</param>
    /// <returns>A task that completes when the draft is deleted.</returns>
    public async Task DeleteAsync(Guid id)
    {
        await this.ready;
        if (!this.bundles.TryRemove(id, out Workspace? workspace)) return;

        await workspace.ExclusiveAsync(() =>
        {
            Directory.Delete(workspace.Directory, true);
            return Task.FromResult(0);
        });
        this.Changed?.Invoke();
    }

    /// <summary>
    ///     Copies a draft and its files.
    /// </summary>
    /// <param name="id">The ID of the draft to copy.</param>
    /// <param name="name">The name of the copy.</param>
    /// <returns>The ID of the copy.</returns>
    /// <exception cref="KeyNotFoundException">The draft does not exist.</exception>
    /// <exception cref="InvalidOperationException">The name is empty or too long.</exception>
    public async Task<Guid> DuplicateAsync(Guid id, string name)
    {
        await this.ready;
        Workspace source = this.Require(id);
        string clean = RequireName(name);
        string directory = this.NewDirectory(out Guid copyId);
        DateTimeOffset now = DateTimeOffset.UtcNow;
        await source.ExclusiveAsync(() =>
        {
            try
            {
                Workspace copy = Workspace.Create(directory, copyId, source.Info with
                {
                    Name = clean,
                    Created = now,
                });
                foreach ((string blob, long size) in source.Blobs)
                {
                    File.Copy(source.BlobPath(blob), copy.BlobPath(blob));
                    copy.Blobs[blob] = size;
                }

                copy.Manifest = source.Manifest with
                {
                    Actions = [.. source.Manifest.Actions],
                };
                copy.Save(now);
                this.bundles[copyId] = copy;
                return Task.FromResult(copyId);
            }
            catch
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
                throw;
            }
        });
        this.Changed?.Invoke();
        return copyId;
    }

    /// <summary>
    ///     Gets a snapshot of a draft.
    /// </summary>
    /// <param name="id">The draft ID.</param>
    /// <returns>The snapshot, or <see langword="null" /> when the draft does not exist.</returns>
    public async Task<BundleDraft?> GetBundleAsync(Guid id)
    {
        await this.ready;
        return this.bundles.GetValueOrDefault(id)?.Snapshot;
    }

    /// <summary>
    ///     Gets an overview of all drafts.
    /// </summary>
    /// <returns>The summaries, ordered by name.</returns>
    public async Task<IReadOnlyList<BundleSummary>> GetBundlesAsync()
    {
        await this.ready;
        return [.. this.bundles.Values.Select(b => b.Summary).OrderBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase)];
    }

    /// <summary>
    ///     Imports a StarBundle ZIP as a new draft.
    /// </summary>
    /// <param name="name">The draft name.</param>
    /// <param name="archive">The StarBundle to import, which is left open.</param>
    /// <param name="cancellationToken">Cancels the import.</param>
    /// <returns>The ID of the new draft.</returns>
    /// <exception cref="InvalidOperationException">The name or a destination path is invalid.</exception>
    /// <exception cref="InvalidDataException">
    ///     The manifest is missing or invalid, or lists a file that is not in the ZIP.
    /// </exception>
    /// <remarks>The most common StarFlags in the manifest become the default for new files.</remarks>
    public async Task<Guid> ImportAsync(string name, Stream archive, CancellationToken cancellationToken)
    {
        await this.ready;
        string clean = RequireName(name);
        await using ZipArchive zip = new(archive, ZipArchiveMode.Read, true);
        StarBundleManifest manifest;
        await using (Stream manifestStream = zip.GetEntry(StarBundleManifest.EntryName) is { } manifestEntry
                         ? await manifestEntry.OpenAsync(cancellationToken)
                         : throw new InvalidDataException(
                             $"The ZIP has no {StarBundleManifest.EntryName}, it isn't a StarBundle."))
        {
            manifest = StarBundleManifest.Read(manifestStream);
        }

        string directory = this.NewDirectory(out Guid id);
        DateTimeOffset now = DateTimeOffset.UtcNow;
        try
        {
            string? starFlags = manifest.Actions.Where(a => a.StarFlags is not null)
                .GroupBy(a => a.StarFlags)
                .MaxBy(g => g.Count())
                ?.Key;
            Workspace workspace = Workspace.Create(directory, id, new Metadata(clean, now, now, starFlags));
            Dictionary<string, string> stored = new(StringComparer.Ordinal);
            for (int i = 0; i < manifest.Actions.Count; i++)
            {
                StarBundleAction action = manifest.Actions[i];
                string? blob = null;
                if (action.Source is { } source && !stored.TryGetValue(source, out blob))
                {
                    ZipArchiveEntry entry = zip.GetEntry(source) ??
                                            throw new InvalidDataException(
                                                $"{source} is listed in the manifest for {action.Destination} but isn't in the ZIP.");
                    await using Stream content = await entry.OpenAsync(cancellationToken);
                    stored[source] = blob = await workspace.StoreAsync(content, cancellationToken);
                }

                manifest.Actions[i] = action with
                {
                    Destination = RequirePath(action.Destination),
                    Source = blob,
                };
            }

            workspace.Manifest = manifest;
            workspace.Save(now);
            this.bundles[id] = workspace;
        }
        catch
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
            throw;
        }

        Log.Information("Imported StarBundle {Version} as draft {BundleId} with {Actions} file actions", manifest.Version, id,
            manifest.Actions.Count);
        this.Changed?.Invoke();
        return id;
    }

    /// <summary>
    ///     Adds actions that delete files from the Star.
    /// </summary>
    /// <param name="id">The draft ID.</param>
    /// <param name="destinations">The file paths on the Star. Existing actions for them are replaced.</param>
    /// <returns>The number of destinations given.</returns>
    /// <exception cref="KeyNotFoundException">The draft does not exist.</exception>
    /// <exception cref="InvalidOperationException">A destination is not a valid Star path.</exception>
    public Task<int> MarkForDeletionAsync(Guid id, IReadOnlyCollection<string> destinations) => this.EditAsync(id, workspace =>
    {
        foreach (string destination in destinations.Select(RequirePath))
            workspace.Put(destination, null, null);
        return Task.FromResult(destinations.Count);
    });

    /// <summary>
    ///     Changes the destinations of files in a draft.
    /// </summary>
    /// <param name="id">The draft ID.</param>
    /// <param name="moves">The new destinations, keyed by current destination.</param>
    /// <returns>The number of files moved.</returns>
    /// <exception cref="KeyNotFoundException">The draft does not exist.</exception>
    /// <exception cref="InvalidOperationException">A new destination is invalid or already in use.</exception>
    public Task<int> MoveAsync(Guid id, IReadOnlyDictionary<string, string> moves) => this.EditAsync(id, workspace =>
    {
        Dictionary<string, string> targets = new(StringComparer.OrdinalIgnoreCase);
        foreach ((string from, string to) in moves) targets[from] = RequirePath(to);

        HashSet<string> taken = new(StringComparer.OrdinalIgnoreCase);
        taken.UnionWith(workspace.Manifest.Actions.Where(a => !targets.ContainsKey(a.Destination)).Select(a => a.Destination));
        if (targets.Values.FirstOrDefault(to => !taken.Add(to)) is { } conflict)
            throw new InvalidOperationException($"{conflict} already exists in this bundle.");

        return Task.FromResult(workspace.Rewrite(a => targets.TryGetValue(a.Destination, out string? to)
            ? a with
            {
                Destination = to,
            }
            : null));
    });

    /// <summary>
    ///     Opens a file of a draft for reading.
    /// </summary>
    /// <param name="id">The draft ID.</param>
    /// <param name="destination">The file path on the Star.</param>
    /// <returns>The file and its content stream, or <see langword="null" /> when there is no such file.</returns>
    public async Task<(BundleFile File, Stream Content)?> OpenFileAsync(Guid id, string destination)
    {
        await this.ready;
        if (this.bundles.GetValueOrDefault(id) is not { } workspace ||
            workspace.Snapshot.Files.FirstOrDefault(f => !f.IsDelete && SamePath(f.Destination, destination)) is not { } file)
            return null;

        try
        {
            return (file, workspace.OpenBlob(file.Action.Source!));
        }
        catch (FileNotFoundException)
        {
            return null;
        }
    }

    /// <summary>
    ///     Removes file actions from a draft.
    /// </summary>
    /// <param name="id">The draft ID.</param>
    /// <param name="destinations">The file paths on the Star.</param>
    /// <returns>The number of actions removed.</returns>
    /// <exception cref="KeyNotFoundException">The draft does not exist.</exception>
    public Task<int> RemoveAsync(Guid id, IReadOnlyCollection<string> destinations) => this.EditAsync(id, workspace =>
    {
        HashSet<string> removing = new(destinations, StringComparer.OrdinalIgnoreCase);
        return Task.FromResult(workspace.Manifest.Actions.RemoveAll(a => removing.Contains(a.Destination)));
    });

    /// <summary>
    ///     Saves the properties of a draft.
    /// </summary>
    /// <param name="id">The draft ID.</param>
    /// <param name="name">The draft name.</param>
    /// <param name="type">The bundle type.</param>
    /// <param name="applyDate">The date on which the bundle applies.</param>
    /// <param name="starFlags">The default StarFlags for new files, or blank for none.</param>
    /// <returns>A task that completes when the draft is saved.</returns>
    /// <exception cref="KeyNotFoundException">The draft does not exist.</exception>
    /// <exception cref="InvalidOperationException">The name is empty or too long.</exception>
    public Task SavePropertiesAsync
        (Guid id, string name, StarBundleType type, DateOnly applyDate, string? starFlags) => this.EditAsync(id, workspace =>
    {
        workspace.Info = workspace.Info with
        {
            Name = RequireName(name),
            StarFlags = CleanFlags(starFlags),
        };
        workspace.Manifest.Type      = type;
        workspace.Manifest.ApplyDate = applyDate;
        return Task.FromResult(0);
    });

    /// <summary>
    ///     Sets the StarFlags of files in a draft.
    /// </summary>
    /// <param name="id">The draft ID.</param>
    /// <param name="destinations">The file paths on the Star.</param>
    /// <param name="starFlags">The StarFlags, or blank to clear them.</param>
    /// <returns>The number of files changed.</returns>
    /// <exception cref="KeyNotFoundException">The draft does not exist.</exception>
    public Task<int> SetStarFlagsAsync(Guid id, IReadOnlyCollection<string> destinations, string? starFlags) => this.EditAsync(id,
        workspace =>
        {
            HashSet<string> changing = new(destinations, StringComparer.OrdinalIgnoreCase);
            string? flags = CleanFlags(starFlags);
            return Task.FromResult(workspace.Rewrite(a => changing.Contains(a.Destination)
                ? a with
                {
                    StarFlags = flags,
                }
                : null));
        });

    /// <summary>
    ///     Updates a file's destination and StarFlags, giving it a new version.
    /// </summary>
    /// <param name="id">The draft ID.</param>
    /// <param name="destination">The current file path on the Star.</param>
    /// <param name="newDestination">The new file path on the Star.</param>
    /// <param name="starFlags">The StarFlags, or blank to clear them.</param>
    /// <returns>A task that completes when the draft is saved.</returns>
    /// <exception cref="KeyNotFoundException">The draft does not exist.</exception>
    /// <exception cref="InvalidOperationException">
    ///     The file is gone, or the new destination is invalid or in use.
    /// </exception>
    public Task UpdateFileAsync(Guid id, string destination, string newDestination, string? starFlags) => this.EditAsync(id,
        workspace =>
        {
            string target = RequirePath(newDestination);
            if (!SamePath(destination, target) && workspace.Manifest.Actions.Exists(a => SamePath(a.Destination, target)))
                throw new InvalidOperationException($"{target} already exists in this bundle.");

            string? flags = CleanFlags(starFlags);
            long version = CurrentVersion();
            int updated = workspace.Rewrite(a => SamePath(a.Destination, destination)
                ? a with
                {
                    Destination = target,
                    StarFlags = flags,
                    Version = version,
                }
                : null);
            return updated > 0
                ? Task.FromResult(updated)
                : throw new InvalidOperationException($"{destination} is no longer in this bundle.");
        });

    private async Task<T> EditAsync<T>(Guid id, Func<Workspace, Task<T>> edit)
    {
        await this.ready;
        Workspace workspace = this.Require(id);
        try
        {
            return await workspace.ExclusiveAsync(async () =>
            {
                try
                {
                    T result = await edit(workspace);
                    workspace.Save(DateTimeOffset.UtcNow);
                    return result;
                }
                catch
                {
                    workspace.Reload();
                    throw;
                }
            });
        }
        finally
        {
            this.Changed?.Invoke();
        }
    }

    private void Load()
    {
        try
        {
            Directory.CreateDirectory(this.root);
            foreach (string directory in Directory.EnumerateDirectories(this.root))
            {
                if (!Guid.TryParseExact(Path.GetFileName(directory), "N", out Guid id)) continue;

                try
                {
                    this.bundles[id] = Workspace.Open(directory, id);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException
                                                      or XmlException or JsonException)
                {
                    Log.Error(exception, "Could not load StarBundle draft {Directory}, skipping it", directory);
                }
            }

            Log.Information("Loaded {Count} StarBundle drafts from {Path}", this.bundles.Count, this.root);
        }
        catch (Exception exception)
        {
            Log.Error(exception, "Could not open the StarBundle library {Path}", this.root);
        }
    }

    private string NewDirectory(out Guid id)
    {
        id = Guid.NewGuid();
        return Path.Combine(this.root, id.ToString("N"));
    }

    private Workspace Require(Guid id) =>
        this.bundles.GetValueOrDefault(id) ?? throw new KeyNotFoundException($"StarBundle draft {id} not found.");

    /// <summary>
    ///     Combines a Star folder and a relative path.
    /// </summary>
    /// <param name="folder">The folder, or an empty string for the top level.</param>
    /// <param name="path">The relative path.</param>
    /// <returns>The combined path.</returns>
    public static string Combine(string folder, string path) => folder.Length == 0
        ? path
        : $"{folder}\\{path}";

    /// <summary>
    ///     Determines whether a file or folder name is valid on a Star.
    /// </summary>
    /// <param name="name">The name to check.</param>
    /// <returns><see langword="true" /> when the name is valid.</returns>
    public static bool IsValidName(string name) => name.Length is > 0 and <= 255 &&
                                                   name is not ("." or "..") &&
                                                   !name.EndsWith('.') &&
                                                   !name.EndsWith(' ') &&
                                                   name.AsSpan().IndexOfAny(InvalidNameChars) < 0 &&
                                                   !name.Any(char.IsControl);

    /// <summary>
    ///     Determines whether a path is inside a folder, ignoring case.
    /// </summary>
    /// <param name="path">The path to check.</param>
    /// <param name="folder">The folder, without a trailing backslash.</param>
    /// <returns><see langword="true" /> when the path is inside the folder at any depth.</returns>
    public static bool IsWithin(string path, string folder) => path.StartsWith(folder + '\\', StringComparison.OrdinalIgnoreCase);

    /// <summary>
    ///     Normalizes a Star path to use single backslashes.
    /// </summary>
    /// <param name="path">The path, with either slash style.</param>
    /// <returns>The normalized path, or <see langword="null" /> when it is empty or has an invalid name.</returns>
    public static string? NormalizePath(string? path)
    {
        string[] parts = (path ?? "").Replace('/', '\\')
            .Split('\\', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts.Length > 0 && Array.TrueForAll(parts, IsValidName)
            ? string.Join('\\', parts)
            : null;
    }

    /// <summary>
    ///     Determines whether two Star paths are equal, ignoring case.
    /// </summary>
    /// <param name="a">The first path.</param>
    /// <param name="b">The second path.</param>
    /// <returns><see langword="true" /> when the paths are equal.</returns>
    public static bool SamePath(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private static string? CleanFlags(string? starFlags) => string.IsNullOrWhiteSpace(starFlags)
        ? null
        : starFlags.Trim();

    private static long CurrentVersion() => StarBundle.VersionAt(DateTimeOffset.UtcNow);

    private static string RequireName(string name) => name.Trim() switch
    {
        { Length: 0 } => throw new InvalidOperationException("A StarBundle name is required."),
        { Length: > MaxNameLength } => throw new InvalidOperationException(
            $"StarBundle names can be at most {MaxNameLength} characters."),
        var trimmed => trimmed,
    };

    private static string RequirePath(string path) =>
        NormalizePath(path) ?? throw new InvalidOperationException($"{path} isn't a valid Star path.");

    private sealed record Metadata(string Name, DateTimeOffset Created, DateTimeOffset Updated, string? StarFlags);

    private sealed class Workspace
    {
        private readonly SemaphoreSlim gate = new(1, 1);

        public Dictionary<string, long> Blobs { get; } = new(StringComparer.Ordinal);

        public string Directory { get; }

        private Guid Id { get; }

        public Metadata Info { get; set; } = null!;

        public StarBundleManifest Manifest { get; set; } = null!;

        public BundleDraft Snapshot { get; private set; } = null!;

        public BundleSummary Summary { get; private set; } = null!;

        private string FilesPath => Path.Combine(this.Directory, "files");

        private Workspace(string directory, Guid id)
        {
            (this.Directory, this.Id) = (directory, id);
        }

        public string BlobPath(string source) => Path.Combine(this.FilesPath, source);

        public async Task<T> ExclusiveAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken = default)
        {
            await this.gate.WaitAsync(cancellationToken);
            try
            {
                return await action();
            }
            finally
            {
                this.gate.Release();
            }
        }

        public FileStream OpenBlob(string source) => new(this.BlobPath(source), FileMode.Open, FileAccess.Read,
            FileShare.Read | FileShare.Delete, 81920, FileOptions.Asynchronous | FileOptions.SequentialScan);

        public void Put(string destination, string? source, long? version)
        {
            List<StarBundleAction> actions = this.Manifest.Actions;
            int index = actions.FindIndex(a => SamePath(a.Destination, destination));
            StarBundleAction action = new(source is null
                    ? StarBundleActionKind.Delete
                    : StarBundleActionKind.Add, destination, source, version,
                index >= 0
                    ? actions[index].StarFlags
                    : this.Info.StarFlags);
            if (index < 0)
            {
                actions.Add(action);
                return;
            }

            actions[index] = action;
            for (int i = actions.Count - 1; i > index; i--)
                if (SamePath(actions[i].Destination, destination))
                    actions.RemoveAt(i);
        }

        public void Reload()
        {
            using (FileStream stream = File.OpenRead(Path.Combine(this.Directory, ManifestFile)))
            {
                this.Manifest = StarBundleManifest.Read(stream);
            }
            this.Info = JsonSerializer.Deserialize<Metadata>(File.ReadAllText(Path.Combine(this.Directory, MetadataFile))) ??
                        this.Info ??
                        throw new InvalidDataException($"{MetadataFile} is empty.");

            System.IO.Directory.CreateDirectory(this.FilesPath);
            this.Blobs.Clear();
            foreach (FileInfo file in new DirectoryInfo(this.FilesPath).EnumerateFiles())
                if (file.Name.StartsWith(IncomingPrefix, StringComparison.Ordinal)) file.Delete();
                else this.Blobs[file.Name] = file.Length;
            if (this.Manifest.Actions.FirstOrDefault(a => a.Source is { } s && !this.Blobs.ContainsKey(s)) is { } missing)
                throw new InvalidDataException($"The bundled file for {missing.Destination} is missing.");

            this.Refresh();
        }

        public int Rewrite(Func<StarBundleAction, StarBundleAction?> rewrite)
        {
            List<StarBundleAction> actions = this.Manifest.Actions;
            int rewritten = 0;
            for (int i = 0; i < actions.Count; i++)
            {
                if (rewrite(actions[i]) is not { } action) continue;

                actions[i] = action;
                rewritten++;
            }

            return rewritten;
        }

        public void Save(DateTimeOffset now)
        {
            this.Info = this.Info with
            {
                Updated = now,
            };
            WriteAtomically(Path.Combine(this.Directory, ManifestFile), this.Manifest.Write());
            WriteAtomically(Path.Combine(this.Directory, MetadataFile), JsonSerializer.Serialize(this.Info));

            HashSet<string> referenced = new(this.Manifest.Actions.Select(a => a.Source).OfType<string>(),
                StringComparer.Ordinal);
            foreach (string orphan in this.Blobs.Keys.Where(b => !referenced.Contains(b)).ToList())
            {
                File.Delete(this.BlobPath(orphan));
                this.Blobs.Remove(orphan);
            }

            this.Refresh();
        }

        public async Task<string> StoreAsync(Stream content, CancellationToken cancellationToken)
        {
            string incoming = this.BlobPath(IncomingPrefix + Guid.NewGuid().ToString("N"));
            byte[] buffer = ArrayPool<byte>.Shared.Rent(81920);
            try
            {
                long length;
                byte[] hash;
                using (IncrementalHash md5 = IncrementalHash.CreateHash(HashAlgorithmName.MD5))
                await using (FileStream file = new(incoming, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920,
                                 FileOptions.Asynchronous))
                {
                    int read;
                    while ((read = await content.ReadAsync(buffer, cancellationToken)) > 0)
                    {
                        md5.AppendData(buffer, 0, read);
                        await file.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                    }

                    (length, hash) = (file.Length, md5.GetHashAndReset());
                }

                string source = $"{length}_{Convert.ToHexStringLower(hash)}";
                if (this.Blobs.ContainsKey(source)) return source;

                File.Move(incoming, this.BlobPath(source), true);
                this.Blobs[source] = length;
                return source;
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
                File.Delete(incoming);
            }
        }

        private void Refresh()
        {
            List<BundleFile> files = this.Manifest.Actions.ConvertAll(a => new BundleFile(a, a.Source is { } s
                ? this.Blobs.GetValueOrDefault(s)
                : 0));
            this.Snapshot = new BundleDraft
            {
                Name      = this.Info.Name,
                Type      = this.Manifest.Type,
                ApplyDate = this.Manifest.ApplyDate,
                StarFlags = this.Info.StarFlags,
                Files     = files,
            };
            long size = this.Manifest.Actions.Select(a => a.Source)
                .OfType<string>()
                .Distinct(StringComparer.Ordinal)
                .Sum(s => this.Blobs.GetValueOrDefault(s));
            this.Summary = new BundleSummary(this.Id, this.Info.Name, this.Manifest.Type, files.Count, size, this.Info.Updated);
        }

        public static Workspace Create(string directory, Guid id, Metadata info)
        {
            Workspace workspace = new(directory, id)
            {
                Info = info,
            };
            System.IO.Directory.CreateDirectory(workspace.FilesPath);
            return workspace;
        }

        public static Workspace Open(string directory, Guid id)
        {
            Workspace workspace = new(directory, id);
            workspace.Reload();
            return workspace;
        }

        private static void WriteAtomically(string path, string text)
        {
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, text);
            File.Move(temporary, path, true);
        }
    }
}
