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
using Constellation.Server.Moon.Delivery;
using Constellation.Server.Moon.Sources;
using Microsoft.EntityFrameworkCore;

namespace Constellation.Server.Moon.Locations;

/// <summary>
///     Resolves the interests of a Star to known locations.
/// </summary>
/// <param name="factory">Creates the database contexts.</param>
/// <param name="national">The national locations to include.</param>
public sealed class LocationResolver(IDbContextFactory<DatabaseContext> factory, NationalLocationList national)
{
    /// <summary>
    ///     Looks up the locations of an interest list and the national locations.
    /// </summary>
    /// <param name="interests">The interests to resolve.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The resolved locations. Unknown locations are left out.</returns>
    public async Task<StarLocations> ResolveAsync(InterestList interests, CancellationToken cancellationToken)
    {
        LocationKey[] keys = [.. interests.Locations.Union(national.Keys)];
        string[] types = [.. keys.Select(wanted => wanted.LocType).Distinct()];
        string[] countries = [.. keys.Select(wanted => wanted.CntryCd).Distinct()];
        string[] ids = [.. keys.Select(wanted => wanted.LocId).Distinct()];

        await using DatabaseContext db = await factory.CreateDbContextAsync(cancellationToken);
        List<Location> candidates = await db.Locations.AsNoTracking()
            .Where(l => types.Contains(l.LocType) && countries.Contains(l.CntryCd) && ids.Contains(l.LocId))
            .ToListAsync(cancellationToken);
        Dictionary<LocationKey, Location> known = candidates.ToDictionary(location => location.Key);

        Location? primary = interests.Primary is { } key
            ? known.GetValueOrDefault(key)
            : null;
        StarLocations locations = new(Known(interests.Locations));
        return locations with
        {
            Areas = interests.Areas,
            Local = [.. locations.Cities.Where(city => city == primary || IsLocal(city))],
            National = Known(national.Keys),
        };

        bool IsLocal(Location city) => city.CntyId is { } county && interests.Areas.Contains(county) ||
                                       city.ZoneId is { } zone && interests.Areas.Contains(zone);

        Location[] Known(IEnumerable<LocationKey> wanted) => [.. wanted.Select(known.GetValueOrDefault).OfType<Location>()];
    }
}
