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

namespace Constellation.Core.Database.Entities;

/// <summary>
///     Composite key of a <see cref="Location" />, written as <c>type_country_id</c>.
/// </summary>
/// <param name="LocType">The location type code.</param>
/// <param name="CntryCd">The country code.</param>
/// <param name="LocId">The location ID.</param>
public readonly record struct LocationKey(string LocType, string CntryCd, string LocId)
{
    /// <inheritdoc />
    public override string ToString() => $"{this.LocType}_{this.CntryCd}_{this.LocId}";

    /// <summary>
    ///     Parses a key in the form <c>type_country_id</c>.
    /// </summary>
    /// <param name="text">The text to parse.</param>
    /// <param name="key">The parsed key, or the default value when parsing fails.</param>
    /// <returns><see langword="true" /> when the text has three non-empty parts.</returns>
    public static bool TryParse(string? text, out LocationKey key)
    {
        if (text?.Trim().Split('_') is [{ Length: > 0 } type, { Length: > 0 } country, { Length: > 0 } id])
        {
            key = new LocationKey(type, country, id);
            return true;
        }

        key = default;
        return false;
    }
}
