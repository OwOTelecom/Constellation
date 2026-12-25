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

namespace Constellation.Server.SCMT.Components;

/// <summary>
///     Formats values for display.
/// </summary>
public static class Formatting
{
    /// <summary>
    ///     Formats a time relative to now.
    /// </summary>
    /// <param name="time">The time, or <see langword="null" /> when it never happened.</param>
    /// <returns>The elapsed time, such as <c>5 minute(s) ago</c>, or <c>never</c>.</returns>
    public static string Ago(DateTimeOffset? time) => (DateTimeOffset.UtcNow - time) switch
    {
        null => "never",
        { TotalMinutes: < 1 } => "just now",
        { TotalHours: < 1 } t => $"{(int)t.TotalMinutes} minute(s) ago",
        { TotalDays: < 1 } t => $"{(int)t.TotalHours} hour(s) ago",
        { TotalDays: < 365 } t => $"{(int)t.TotalDays} day(s) ago",
        var t => $"approximately {(int)(t.Value.TotalDays / 365)} year(s) ago",
    };

    /// <summary>
    ///     Capitalizes the first character of text.
    /// </summary>
    /// <param name="text">The text to capitalize.</param>
    /// <returns>The capitalized text.</returns>
    public static string Capitalize(string text) => text.Length == 0
        ? text
        : char.ToUpperInvariant(text[0]) + text[1..];

    /// <summary>
    ///     Formats a time in the server's time zone and current culture.
    /// </summary>
    /// <param name="time">The time to format.</param>
    /// <returns>The short date and time.</returns>
    public static string Local(DateTimeOffset time) => time.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);

    /// <summary>
    ///     Formats a time in the server's time zone, if there is one.
    /// </summary>
    /// <param name="time">The time, or <see langword="null" /> when it never happened.</param>
    /// <returns>The short date and time, or <c>Never</c>.</returns>
    public static string LocalOrNever(DateTimeOffset? time) => time is { } t
        ? Local(t)
        : "Never";

    /// <summary>
    ///     Formats a count with its noun.
    /// </summary>
    /// <param name="count">The number of items.</param>
    /// <param name="noun">The singular noun, which is pluralized with an <c>s</c>.</param>
    /// <returns>The count and noun.</returns>
    public static string Plural(int count, string noun) => count == 1
        ? $"1 {noun}"
        : $"{count:N0} {noun}s";

    /// <summary>
    ///     Formats a byte count with a suitable unit.
    /// </summary>
    /// <param name="bytes">The number of bytes.</param>
    /// <returns>The size in bytes, KB, MB or GB.</returns>
    public static string Size(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} bytes",
        < 1024 * 1024 => $"{bytes / 1024d:0.#} KB",
        < 1024L * 1024 * 1024 => $"{bytes / (1024d * 1024):0.#} MB",
        _ => $"{bytes / (1024d * 1024 * 1024):0.##} GB",
    };
}
