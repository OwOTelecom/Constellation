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

namespace Constellation.Core.Weather.Records;

/// <summary>
///     The format of a record's expiration timestamp.
/// </summary>
public enum RecordTimeFormat
{
    /// <summary>
    ///     No expiration timestamp is declared.
    /// </summary>
    None,

    /// <summary>
    ///     A local time in <see cref="DataRecordAttribute.DateFormat" />.
    /// </summary>
    Local,

    /// <summary>
    ///     A UTC time in <see cref="DataRecordAttribute.DateFormat" />.
    /// </summary>
    Utc,

    /// <summary>
    ///     An Eastern time in <see cref="DataRecordAttribute.DateFormat" />.
    /// </summary>
    Eastern,

    /// <summary>
    ///     An epoch timestamp.
    /// </summary>
    Epoch,
}
