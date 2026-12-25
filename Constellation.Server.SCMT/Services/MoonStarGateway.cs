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
using Constellation.Server.Moon.Delivery;
using Constellation.Server.SCMT.Models;

namespace Constellation.Server.SCMT.Services;

/// <summary>
///     Delivers Moon data to Stars through SCMT.
/// </summary>
/// <param name="stars">The service that reaches the Stars.</param>
/// <param name="configs">The service that supplies the Stars' configs.</param>
public sealed class MoonStarGateway(StarService stars, ConfigService configs) : IStarGateway
{
    /// <inheritdoc />
    public async Task<string?> DeliverAsync
        (Guid starId, string fileName, byte[] content, bool priority, CancellationToken cancellationToken)
    {
        ExecOutcome outcome = await stars.StoreDataAsync(starId, fileName, content, priority, cancellationToken);
        return outcome.Success
            ? null
            : outcome.Error ?? outcome.Output ?? "The Star reported no reason.";
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<StarTarget>> GetStarsAsync()
    {
        List<StarTarget> targets = [];
        foreach (Star star in await stars.GetStarsAsync())
        {
            if (star is not { Connected: true, DataDelivery: true, Model: StarModel.I2 }) continue;

            Config? config = await configs.GetConfigAsync(star.Settings.ConfigId);
            ConfigProfile? profile = star.RemovedFromService
                ? config?.R
                : config?.Main;
            InterestList interests = InterestList.FromConfig(profile?.Items?.Select(item => (item.Key, item.Value)) ?? []);
            if (interests.Locations.Count > 0) targets.Add(new StarTarget(star.Id, interests));
        }

        return targets;
    }
}
