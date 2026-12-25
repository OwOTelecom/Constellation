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
using System.Text;
using System.Xml;

namespace Constellation.Server.SCMT.Archives;

/// <summary>
///     The StarBundle types a manifest can declare.
/// </summary>
public enum StarBundleType
{
    /// <summary>
    ///     The <c>Managed</c> bundle type.
    /// </summary>
    Managed,
    /// <summary>
    ///     The <c>Changeset</c> bundle type.
    /// </summary>
    Changeset,
}

/// <summary>
///     The file actions a StarBundle can perform.
/// </summary>
public enum StarBundleActionKind
{
    /// <summary>
    ///     Adds a file to the Star.
    /// </summary>
    Add,
    /// <summary>
    ///     Deletes a file from the Star.
    /// </summary>
    Delete,
}

/// <summary>
///     A file action in a StarBundle manifest.
/// </summary>
/// <param name="Kind">The action to perform.</param>
/// <param name="Destination">The file path on the Star.</param>
/// <param name="Source">The ZIP entry with the content, or <see langword="null" /> for a deletion.</param>
/// <param name="Version">The file version, or <see langword="null" /> when unspecified.</param>
/// <param name="StarFlags">The StarFlags attribute, or <see langword="null" /> when unspecified.</param>
public sealed record StarBundleAction
    (StarBundleActionKind Kind, string Destination, string? Source, long? Version, string? StarFlags);

/// <summary>
///     The manifest that describes the contents of a StarBundle.
/// </summary>
public sealed record StarBundleManifest
{
    /// <summary>
    ///     The path of the manifest inside the ZIP.
    /// </summary>
    public const string EntryName = "MetaData/manifest.xml";

    private const string DateFormat = "MM/dd/yyyy";

    /// <summary>
    ///     The bundle version, in UTC ticks when generated here.
    /// </summary>
    public long Version { get; set; }

    /// <summary>
    ///     The date on which the bundle applies.
    /// </summary>
    public DateOnly ApplyDate { get; set; }

    /// <summary>
    ///     The bundle type.
    /// </summary>
    public StarBundleType Type { get; set; }

    /// <summary>
    ///     The file actions in manifest order.
    /// </summary>
    public List<StarBundleAction> Actions { get; init; } = [];

    /// <summary>
    ///     Writes the manifest as XML with CRLF line endings.
    /// </summary>
    /// <returns>The manifest text.</returns>
    public string Write()
    {
        const string nl = "\r\n";
        StringBuilder sb = new();
        sb.Append("<StarBundle>")
            .Append(nl)
            .Append("  <Version>")
            .Append(this.Version.ToString(CultureInfo.InvariantCulture))
            .Append("</Version>")
            .Append(nl)
            .Append("  <ApplyDate>")
            .Append(this.ApplyDate.ToString(DateFormat, CultureInfo.InvariantCulture))
            .Append("</ApplyDate>")
            .Append(nl)
            .Append("  <Type>")
            .Append(this.Type.ToString())
            .Append("</Type>")
            .Append(nl)
            .Append("  <FileActions>")
            .Append(nl);

        foreach (StarBundleAction action in this.Actions)
        {
            sb.Append("    <").Append(action.Kind.ToString());
            if (action.Source is not null) Attribute(sb, "src", action.Source);
            Attribute(sb, "dest", action.Destination);
            if (action.Version is { } version) Attribute(sb, "version", version.ToString(CultureInfo.InvariantCulture));
            if (action.StarFlags is not null) Attribute(sb, "starFlags", action.StarFlags);
            sb.Append(" />").Append(nl);
        }

        return sb.Append("  </FileActions>").Append(nl).Append("</StarBundle>").ToString();
    }

    /// <summary>
    ///     Reads a manifest from XML.
    /// </summary>
    /// <param name="stream">The stream to read.</param>
    /// <returns>The parsed manifest.</returns>
    /// <exception cref="InvalidDataException">
    ///     The manifest is incomplete, invalid or has an unsupported element.
    /// </exception>
    public static StarBundleManifest Read(Stream stream)
    {
        StarBundleManifest manifest = new();
        HashSet<string> seen = new(StringComparer.Ordinal);
        using XmlReader reader = XmlReader.Create(stream, HeadendArchive.ReaderSettings);
        if (!reader.ReadToFollowing("StarBundle")) throw new InvalidDataException("The manifest has no StarBundle element.");

        reader.Read();
        while (!reader.EOF)
        {
            if (reader.NodeType == XmlNodeType.Element) seen.Add(ReadElement(reader, manifest));
            else reader.Read();
        }

        return seen.Contains("Version") && seen.Contains("Type")
            ? manifest
            : throw new InvalidDataException("The manifest is missing its Version or Type.");
    }

    private static void Attribute(StringBuilder sb, string name, string value) =>
        sb.Append(' ').Append(name).Append("=\"").Append(HeadendArchive.Escape(value)).Append('"');

    private static DateOnly ParseApplyDate(string value) => DateOnly.TryParseExact(value.Trim(), DateFormat,
        CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date)
        ? date
        : throw new InvalidDataException($"The manifest apply date isn't in {DateFormat} format.");

    private static StarBundleType ParseType(string value) => Enum.TryParse(value.Trim(), true, out StarBundleType type)
        ? type
        : throw new InvalidDataException("The manifest type isn't Managed or Changeset.");

    private static long ParseVersion(string value) => long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture,
        out long version)
        ? version
        : throw new InvalidDataException("The manifest version isn't a number.");

    private static StarBundleAction ReadAction(XmlReader reader)
    {
        StarBundleActionKind kind = reader.Name == "Add"
            ? StarBundleActionKind.Add
            : StarBundleActionKind.Delete;
        string destination = reader.GetAttribute("dest") is { Length: > 0 } dest
            ? dest
            : throw new InvalidDataException($"A <{reader.Name}> file action has no dest.");
        string? source = reader.GetAttribute("src");
        if (kind == StarBundleActionKind.Add && string.IsNullOrEmpty(source))
            throw new InvalidDataException($"The <Add> file action for {destination} has no src.");

        long? version = reader.GetAttribute("version") switch
        {
            null => null,
            var text when long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out long value) => value,
            _ => throw new InvalidDataException($"The file action for {destination} has a version that isn't a number."),
        };
        return new StarBundleAction(kind, destination, kind == StarBundleActionKind.Add
            ? source
            : null, version, reader.GetAttribute("starFlags"));
    }

    private static string ReadElement(XmlReader reader, StarBundleManifest manifest)
    {
        string name = reader.Name;
        switch (name)
        {
            case "Version":
                manifest.Version = ParseVersion(reader.ReadElementContentAsString());
                break;
            case "ApplyDate":
                manifest.ApplyDate = ParseApplyDate(reader.ReadElementContentAsString());
                break;
            case "Type":
                manifest.Type = ParseType(reader.ReadElementContentAsString());
                break;
            case "FileActions":
                reader.Read();
                break;
            case "Add" or "Delete":
                manifest.Actions.Add(ReadAction(reader));
                reader.Skip();
                break;
            default:
                throw new InvalidDataException($"The manifest has an unsupported <{name}> element.");
        }

        return name;
    }
}
