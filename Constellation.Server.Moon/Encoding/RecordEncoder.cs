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

using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Serialization;
using Constellation.Core.Weather.Records;

namespace Constellation.Server.Moon.Encoding;

/// <summary>
///     Encodes records as XML data files.
/// </summary>
public static class RecordEncoder
{
    private static readonly ILogger Log = Serilog.Log.ForContext(typeof(RecordEncoder));

    private static readonly XmlSerializerNamespaces NoNamespaces = new([XmlQualifiedName.Empty]);

    private static readonly ConcurrentDictionary<Type, XmlSerializer> Serializers = new();

    private static readonly XmlWriterSettings WriterSettings = new()
    {
        Encoding = new UTF8Encoding(false),
    };

    /// <summary>
    ///     Encodes the valid records of one type into a single file.
    /// </summary>
    /// <param name="recordType">The record type, which must have a <see cref="DataRecordAttribute" />.</param>
    /// <param name="records">The records to encode.</param>
    /// <returns>The encoded file, or <see langword="null" /> when no record is valid.</returns>
    /// <remarks>
    ///     Records with an empty key or invalid expiration are skipped. Only the first record of each key is kept.
    /// </remarks>
    public static EncodedRecords? Encode(Type recordType, IEnumerable<I2Record> records)
    {
        DataRecordAttribute descriptor = DataRecordAttribute.Of(recordType);
        Dictionary<string, XmlElement> elements = new(StringComparer.Ordinal);
        foreach (I2Record record in records)
        {
            XmlElement element = Serialize(recordType, descriptor.RecordType, record);
            if (Validate(element, descriptor, out string key) is { } error)
                Log.Warning("Skipping {RecordType} record {Key} because {Error}", descriptor.RecordType, key, error);
            else elements.TryAdd(key, element);
        }

        if (elements.Count == 0) return null;

        using MemoryStream buffer = new();
        using (XmlWriter writer = XmlWriter.Create(buffer, WriterSettings))
        {
            writer.WriteStartElement("Data");
            writer.WriteAttributeString("type", descriptor.RecordType);
            foreach (XmlElement element in elements.Values) element.WriteTo(writer);
            writer.WriteEndElement();
        }

        return new EncodedRecords($"Moon{descriptor.RecordType}.xml", buffer.ToArray(), elements.Count);
    }

    private static XmlElement Serialize(Type type, string elementName, I2Record record)
    {
        XmlSerializer serializer = Serializers.GetOrAdd(type, t => new XmlSerializer(t, new XmlRootAttribute(elementName)));
        XmlDocument document = new();
        using (XmlWriter writer = document.CreateNavigator()!.AppendChild())
        {
            serializer.Serialize(writer, record, NoNamespaces);
        }
        return document.DocumentElement!;
    }

    private static string? Validate(XmlElement element, DataRecordAttribute descriptor, out string key)
    {
        string[] parts = [.. descriptor.Key.Select(part => element.SelectSingleNode(part)?.InnerText.Trim() ?? "")];
        key = string.Join('_', parts);
        if (Array.IndexOf(parts, "") is >= 0 and var missing) return $"{descriptor.Key[missing]} is empty";
        if (descriptor is not { ExpirationType: not RecordTimeFormat.None, ExpirationXPath: { } path }) return null;

        string expiration = element.SelectSingleNode(path)?.InnerText ?? "";
        bool valid = descriptor.ExpirationType == RecordTimeFormat.Epoch
            ? long.TryParse(expiration, NumberStyles.None, CultureInfo.InvariantCulture, out _)
            : DateTime.TryParseExact(expiration, DataRecordAttribute.DateFormat, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out _);
        return valid
            ? null
            : $"{path} is not a valid expiration";
    }
}
