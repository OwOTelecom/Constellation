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

namespace Constellation.Server.Moon.Encoding;

/// <summary>
///     An encoded data file that is ready for delivery.
/// </summary>
/// <param name="FileName">The name of the file.</param>
/// <param name="Content">The XML content of the file.</param>
/// <param name="Count">The number of records in the file.</param>
public sealed record EncodedRecords(string FileName, byte[] Content, int Count);
