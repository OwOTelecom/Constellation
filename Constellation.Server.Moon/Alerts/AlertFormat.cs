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

using System.Globalization;
using System.Text.RegularExpressions;
using Constellation.Core.Weather.Records;

namespace Constellation.Server.Moon.Alerts;

/// <summary>
///     Formats alert times and text for records.
/// </summary>
public static partial class AlertFormat
{
    private static readonly long MaxUnixSeconds = DateTimeOffset.MaxValue.ToUnixTimeSeconds();

    /// <summary>
    ///     Converts a Unix timestamp in seconds or milliseconds.
    /// </summary>
    /// <param name="timestamp">The timestamp. Values too large to be seconds are read as milliseconds.</param>
    /// <returns>
    ///     The time, or <see langword="null" /> when the timestamp is missing, not positive or out of range.
    /// </returns>
    public static DateTimeOffset? FromUnix(long? timestamp)
    {
        if (timestamp is not > 0) return null;

        long seconds = timestamp.Value > MaxUnixSeconds
            ? timestamp.Value / 1000
            : timestamp.Value;
        return seconds > MaxUnixSeconds
            ? null
            : DateTimeOffset.FromUnixTimeSeconds(seconds);
    }

    /// <summary>
    ///     Collapses whitespace and control characters into single spaces.
    /// </summary>
    /// <param name="text">The text to collapse.</param>
    /// <returns>The trimmed text, or <see langword="null" /> when it is blank.</returns>
    public static string? SingleLine(string? text) => string.IsNullOrWhiteSpace(text)
        ? null
        : BreakRegex().Replace(text, " ").Trim();

    /// <summary>
    ///     Formats a time in UTC using <see cref="DataRecordAttribute.DateFormat" />.
    /// </summary>
    /// <param name="time">The time to format.</param>
    /// <returns>The formatted time.</returns>
    public static string Time(DateTimeOffset time) =>
        time.UtcDateTime.ToString(DataRecordAttribute.DateFormat, CultureInfo.InvariantCulture);

    /// <summary>
    ///     Formats a time in UTC to the minute, as used by alert events.
    /// </summary>
    /// <param name="time">The time to format.</param>
    /// <returns>The formatted time.</returns>
    public static string MinuteTime(DateTimeOffset time) =>
        time.UtcDateTime.ToString("yyyyMMddHHmm", CultureInfo.InvariantCulture);

    [GeneratedRegex(@"[\s\p{Cc}]+", RegexOptions.CultureInvariant)]
    private static partial Regex BreakRegex();
}
