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
using System.Security.Cryptography;
using Constellation.Core.Weather.Records;
using Constellation.Server.Moon.Configuration;
using Constellation.Server.Moon.Encoding;
using Constellation.Server.Moon.Locations;
using Constellation.Server.Moon.Sources;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Constellation.Server.Moon.Delivery;

/// <summary>
///     Periodically collects records from every source and delivers them to the Stars.
/// </summary>
/// <param name="sources">The record sources to run.</param>
/// <param name="stars">The gateway to the Stars.</param>
/// <param name="importer">Imports the locations before the first delivery.</param>
/// <param name="resolver">Resolves the interests of each Star.</param>
/// <param name="options">The configured options.</param>
/// <remarks>
///     A Star is served again once the source's interval has passed or its interests change. Unchanged records are
///     skipped when <see cref="IRecordSource.OnlyWhenChanged" /> is set.
/// </remarks>
public sealed class RecordDeliveryService
(
    IEnumerable<IRecordSource> sources,
    IStarGateway stars,
    LocationImporter importer,
    LocationResolver resolver,
    IOptions<MoonOptions> options
) : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(1);
    private static readonly ILogger Log = Serilog.Log.ForContext<RecordDeliveryService>();

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled) return;

        await RepeatAsync("import locations", async () =>
        {
            await importer.ImportIfEmptyAsync(stoppingToken);
            return true;
        }, stoppingToken);
        await Task.WhenAll(sources.Select(source => this.RunAsync(source, stoppingToken)));
    }

    private async Task<string?> DeliverAsync
        (IRecordSource source, string recordType, StarTarget star, string? lastHash, CancellationToken cancellationToken)
    {
        try
        {
            IReadOnlyList<I2Record> records = await source.CollectAsync(
                await resolver.ResolveAsync(star.Interests, cancellationToken), cancellationToken);
            if (RecordEncoder.Encode(source.RecordType, records) is not { } encoded) return null;

            string hash = Convert.ToHexString(SHA256.HashData(encoded.Content));
            if (source.OnlyWhenChanged && hash == lastHash) return hash;

            if (await stars.DeliverAsync(star.Id, encoded.FileName, encoded.Content, source.Priority, cancellationToken) is
                { } error)
            {
                Log.Warning("Could not deliver {RecordType} to Star {StarId}: {Error}", recordType, star.Id, error);
                return null;
            }

            Log.Information("Delivered {Count} {RecordType} records to Star {StarId}", encoded.Count, recordType, star.Id);
            return hash;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            Log.Error(exception, "Could not deliver {RecordType} to Star {StarId}", recordType, star.Id);
            return null;
        }
    }

    private Task RunAsync(IRecordSource source, CancellationToken stoppingToken)
    {
        string recordType = DataRecordAttribute.Of(source.RecordType).RecordType;
        Dictionary<Guid, Delivery> deliveries = [];
        return RepeatAsync($"deliver {recordType}", async () =>
        {
            foreach (StarTarget star in await stars.GetStarsAsync())
            {
                if (deliveries.TryGetValue(star.Id, out Delivery? last) && !last.IsDue(star, source.Interval)) continue;

                long started = Stopwatch.GetTimestamp();
                string? lastHash = last is not null && star.Interests.Matches(last.Interests)
                    ? last.Hash
                    : null;
                if (await this.DeliverAsync(source, recordType, star, lastHash, stoppingToken) is { } hash)
                    deliveries[star.Id] = new Delivery(started, star.Interests, hash);
            }

            return false;
        }, stoppingToken);
    }

    private static async Task RepeatAsync(string operation, Func<Task<bool>> action, CancellationToken stoppingToken)
    {
        while (true)
        {
            try
            {
                if (await action()) return;
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                Log.Error(exception, "Could not {Operation}, retrying in {Delay}", operation, CheckInterval);
            }

            await Task.Delay(CheckInterval, stoppingToken);
        }
    }

    private sealed record Delivery(long Started, InterestList Interests, string Hash)
    {
        public bool IsDue(StarTarget star, TimeSpan interval) => Stopwatch.GetElapsedTime(this.Started) >= interval ||
                                                                 !star.Interests.Matches(this.Interests);
    }
}
