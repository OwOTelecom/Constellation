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

using Constellation.Core.Weather.Records;
using JetBrains.Annotations;

namespace Constellation.Server.Moon.Sources;

/// <summary>
///     Collects one type of record for delivery to Stars.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithInheritors)]
public interface IRecordSource
{
    /// <summary>
    ///     The time between deliveries to the same Star.
    /// </summary>
    TimeSpan Interval { get; }

    /// <summary>
    ///     Whether the records are delivered as priority data. Defaults to <see langword="false" />.
    /// </summary>
    bool Priority => false;

    /// <summary>
    ///     Whether the records are only delivered when they have changed. Defaults to <see langword="false" />.
    /// </summary>
    bool OnlyWhenChanged => false;

    /// <summary>
    ///     The type of the collected records.
    /// </summary>
    Type RecordType { get; }

    /// <summary>
    ///     Collects the records for the locations of a Star.
    /// </summary>
    /// <param name="interests">The locations to collect records for.</param>
    /// <param name="cancellationToken">Cancels the collection.</param>
    /// <returns>The collected records. Nothing is delivered when it is empty.</returns>
    Task<IReadOnlyList<I2Record>> CollectAsync(StarLocations interests, CancellationToken cancellationToken);
}
