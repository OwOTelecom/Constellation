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

using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

namespace Constellation.Server.SCMT.Archives;

/// <summary>
///     The kinds of file found in a headend config archive.
/// </summary>
public enum HeadendFileKind
{
    /// <summary>
    ///     A <c>MachineProductCfg</c> file of config keys and values.
    /// </summary>
    MachineProduct,
    /// <summary>
    ///     A <c>StarFlags</c> file listing the flags of a Star.
    /// </summary>
    StarFlags,
    /// <summary>
    ///     A <c>BackChannelConfig</c> file.
    /// </summary>
    BackChannel,
    /// <summary>
    ///     An <c>AffiliateAds</c> file of crawls.
    /// </summary>
    AffiliateAds,
    /// <summary>
    ///     A product config file under <c>Products</c>.
    /// </summary>
    Product,
}

/// <summary>
///     Identifies a file in a headend config archive.
/// </summary>
/// <param name="Kind">The kind of file.</param>
/// <param name="Id">The six-digit headend ID.</param>
/// <param name="R">Whether the file belongs to the Remove from Service (R) config.</param>
/// <param name="ProductPath">
///     The product path without ID or extension, or <see langword="null" /> for other kinds.
/// </param>
public readonly record struct HeadendFile(HeadendFileKind Kind, string Id, bool R, string? ProductPath);

/// <summary>
///     Reads and writes the files of a headend config archive.
/// </summary>
public static partial class HeadendArchive
{
    /// <summary>
    ///     The XML reader settings that skip comments and whitespace.
    /// </summary>
    internal static readonly XmlReaderSettings ReaderSettings = new()
    {
        IgnoreComments   = true,
        IgnoreWhitespace = true,
    };

    /// <summary>
    ///     Identifies a headend file from its path.
    /// </summary>
    /// <param name="path">The archive path, with either slash style and any leading folders.</param>
    /// <returns>The identified file, or <see langword="null" /> when the path is not recognised.</returns>
    public static HeadendFile? Classify(string path)
    {
        string[] parts = path.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        int root = Array.FindIndex(parts, p => p is "Config" or "Events" or "Products");
        if (root < 0 ||
            root == parts.Length - 1 ||
            parts.AsSpan(root + 1).ContainsAny(".", "..") ||
            FileNameRegex().Match(parts[^1]) is not { Success: true } m) return null;

        string name = m.Groups["name"].Value, id = m.Groups["id"].Value;
        bool r = m.Groups["r"].Length > 0;
        return (parts[root], name, root + 2 == parts.Length) switch
        {
            ("Config", "MachineProductCfg", true) => new HeadendFile(HeadendFileKind.MachineProduct, id, r, null),
            ("Config", "StarFlags", true) => new HeadendFile(HeadendFileKind.StarFlags, id, r, null),
            ("Config", "BackChannelConfig", true) when !r => new HeadendFile(HeadendFileKind.BackChannel, id, false, null),
            ("Events", "AffiliateAds", true) when !r => new HeadendFile(HeadendFileKind.AffiliateAds, id, false, null),
            ("Products", _, _) when !r => new HeadendFile(HeadendFileKind.Product, id, false,
                string.Join('/', parts[(root + 1)..^1].Append(name))),
            _ => null,
        };
    }

    /// <summary>
    ///     Escapes text for use in XML content or a double-quoted attribute.
    /// </summary>
    /// <param name="value">The text to escape.</param>
    /// <returns>The escaped text.</returns>
    public static string Escape(string value) => value.IndexOfAny(['&', '<', '>', '"']) < 0
        ? value
        : value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

    /// <summary>
    ///     Determines whether text contains a CRLF line ending.
    /// </summary>
    /// <param name="text">The text to inspect.</param>
    /// <returns><see langword="true" /> when at least one CRLF is present.</returns>
    public static bool IsCrLf(string text) => text.Contains("\r\n", StringComparison.Ordinal);

    /// <summary>
    ///     Gets the archive path of a headend file.
    /// </summary>
    /// <param name="file">The file to locate.</param>
    /// <returns>The path relative to the archive's config root, with forward slashes.</returns>
    public static string PathOf(HeadendFile file) => file.Kind switch
    {
        HeadendFileKind.MachineProduct => $"Config/MachineProductCfg_{(file.R ? "R" : "")}{file.Id}.xml",
        HeadendFileKind.StarFlags => $"Config/StarFlags_{(file.R ? "R" : "")}{file.Id}.xml",
        HeadendFileKind.BackChannel => $"Config/BackChannelConfig_{file.Id}.xml",
        HeadendFileKind.AffiliateAds => $"Events/AffiliateAds_{file.Id}.xml",
        _ => $"Products/{file.ProductPath}_{file.Id}.xml",
    };

    /// <summary>
    ///     Reads the config items of a <c>MachineProductCfg</c> file.
    /// </summary>
    /// <param name="xml">The file text.</param>
    /// <returns>The keys and values in file order. Missing attributes become empty strings.</returns>
    public static List<(string Key, string Value)> ReadMachineProduct(string xml)
    {
        List<(string, string)> items = new(272);
        using XmlReader reader = XmlReader.Create(new StringReader(xml), ReaderSettings);
        while (reader.ReadToFollowing("ConfigItem"))
            items.Add((reader.GetAttribute("key") ?? "", reader.GetAttribute("value") ?? ""));
        return items;
    }

    /// <summary>
    ///     Reads the flags of a <c>StarFlags</c> file.
    /// </summary>
    /// <param name="xml">The file text.</param>
    /// <returns>The flags in file order.</returns>
    public static List<string> ReadStarFlags(string xml)
    {
        List<string> flags = [];
        using XmlReader reader = XmlReader.Create(new StringReader(xml), ReaderSettings);
        reader.ReadToFollowing("Flag");
        while (!reader.EOF)
            if (reader is { NodeType: XmlNodeType.Element, Name: "Flag" }) flags.Add(reader.ReadElementContentAsString());
            else reader.Read();
        return flags;
    }

    /// <summary>
    ///     Reads an archive entry as text, defaulting to UTF-8 without a byte order mark.
    /// </summary>
    /// <param name="entry">The entry to read.</param>
    /// <returns>The entry text.</returns>
    public static string ReadText(ZipArchiveEntry entry)
    {
        using StreamReader reader = new(entry.Open(), Encoding.UTF8, true);
        return reader.ReadToEnd();
    }

    /// <summary>
    ///     Adds a UTF-8 text entry to an archive.
    /// </summary>
    /// <param name="zip">The archive to add to.</param>
    /// <param name="path">The entry path.</param>
    /// <param name="text">The entry text.</param>
    public static void WriteEntry(ZipArchive zip, string path, string text)
    {
        using Stream stream = zip.CreateEntry(path, CompressionLevel.Optimal).Open();
        stream.Write(Encoding.UTF8.GetBytes(text));
    }

    /// <summary>
    ///     Writes config items as a <c>MachineProductCfg</c> file.
    /// </summary>
    /// <param name="items">The keys and values to write, in order.</param>
    /// <param name="crLf">Whether to use CRLF line endings instead of LF.</param>
    /// <returns>The file text.</returns>
    public static string WriteMachineProduct(IEnumerable<(string Key, string Value)> items, bool crLf)
    {
        string nl = NewLine(crLf);
        StringBuilder sb = new(16 * 1024);
        sb.Append("<Config>").Append(nl).Append("  <ConfigDef>").Append(nl).Append("    <ConfigItems>").Append(nl);
        foreach ((string key, string value) in items)
            sb.Append("      <ConfigItem key=\"")
                .Append(Escape(key))
                .Append("\" value=\"")
                .Append(Escape(value))
                .Append("\" />")
                .Append(nl);
        return sb.Append("    </ConfigItems>").Append(nl).Append("  </ConfigDef>").Append(nl).Append("</Config>").ToString();
    }

    /// <summary>
    ///     Writes flags as a <c>StarFlags</c> file.
    /// </summary>
    /// <param name="flags">The flags to write, in order.</param>
    /// <param name="crLf">Whether to use CRLF line endings instead of LF.</param>
    /// <returns>The file text.</returns>
    public static string WriteStarFlags(IEnumerable<string> flags, bool crLf)
    {
        string nl = NewLine(crLf);
        StringBuilder sb = new("<StarFlags>");
        foreach (string flag in flags) sb.Append(nl).Append("  <Flag>").Append(Escape(flag)).Append("</Flag>");
        return sb.Append(nl).Append("</StarFlags>").ToString();
    }

    private static string NewLine(bool crLf) => crLf
        ? "\r\n"
        : "\n";

    [GeneratedRegex(@"^(?<name>.+)_(?<r>R?)(?<id>\d{6})\.xml$", RegexOptions.CultureInvariant)]
    private static partial Regex FileNameRegex();
}
