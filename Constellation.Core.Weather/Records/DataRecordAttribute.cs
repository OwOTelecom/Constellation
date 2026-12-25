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

using System.Reflection;
using JetBrains.Annotations;

namespace Constellation.Core.Weather.Records;

/// <summary>
///     Describes how a record type is named, keyed and expired.
/// </summary>
/// <param name="recordType">The record type name.</param>
/// <param name="key">The XPath expressions that select the parts of the record key.</param>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class DataRecordAttribute(string recordType, params string[] key) : Attribute
{
    /// <summary>
    ///     The format of record timestamps other than <see cref="RecordTimeFormat.Epoch" />.
    /// </summary>
    public const string DateFormat = "yyyyMMddHHmmss";

    /// <summary>
    ///     The record type name, also used as the XML element name.
    /// </summary>
    public string RecordType { get; } = recordType;

    /// <summary>
    ///     The XPath expressions that select the parts of the record key.
    /// </summary>
    /// <remarks>Every selected value must be non-empty for the record to be delivered.</remarks>
    public IReadOnlyList<string> Key { get; } = key;

    /// <summary>
    ///     The XPath expression that selects the expiration timestamp, or <see langword="null" /> for none.
    /// </summary>
    public string? ExpirationXPath { get; init; }

    /// <summary>
    ///     The expiration offset declared for the record type.
    /// </summary>
    [UsedImplicitly]
    public long ExpirationTime { get; init; }

    /// <summary>
    ///     The format of the timestamp at <see cref="ExpirationXPath" />.
    /// </summary>
    public RecordTimeFormat ExpirationType { get; init; }

    /// <summary>
    ///     Gets the attribute declared on a record type.
    /// </summary>
    /// <param name="type">The record type to inspect.</param>
    /// <returns>The attribute declared on <paramref name="type" />.</returns>
    /// <exception cref="InvalidOperationException">The type does not declare the attribute.</exception>
    public static DataRecordAttribute Of(Type type) => type.GetCustomAttribute<DataRecordAttribute>() ??
                                                       throw new InvalidOperationException(
                                                           $"{type.Name} has no {nameof(DataRecordAttribute)}.");
}
