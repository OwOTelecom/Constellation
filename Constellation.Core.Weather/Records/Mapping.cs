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

using System.Xml.Serialization;

namespace Constellation.Core.Weather.Records;

/// <summary>
///     A named record that maps keys to icons and phrases, and lists holidays.
/// </summary>
[DataRecord("Mapping", "@name")]
public sealed class Mapping : I2Record
{
    /// <summary>
    ///     The mapping identifier.
    /// </summary>
    [XmlAttribute("id")]
    public string? Id { get; set; }

    /// <summary>
    ///     The mapping name, which keys the record.
    /// </summary>
    [XmlAttribute("name")]
    public string? Name { get; set; }

    /// <summary>
    ///     The icon and phrase entries.
    /// </summary>
    [XmlElement("Entry")]
    public MappingEntry[]? Entries { get; set; }

    /// <summary>
    ///     The holiday entries.
    /// </summary>
    [XmlElement("Holiday")]
    public MappingHoliday[]? Holidays { get; set; }
}

/// <summary>
///     The icons and weather phrases for one key.
/// </summary>
public sealed class MappingEntry : ExtensibleElement
{
    /// <summary>
    ///     The key that the entry applies to.
    /// </summary>
    [XmlAttribute("key")]
    public string? Key { get; set; }

    /// <summary>
    ///     The daytime icon.
    /// </summary>
    [XmlElement("DayIcon")]
    public string? DayIcon { get; set; }

    /// <summary>
    ///     The nighttime icon.
    /// </summary>
    [XmlElement("NightIcon")]
    public string? NightIcon { get; set; }

    /// <summary>
    ///     The file of the daytime icon.
    /// </summary>
    [XmlElement("DayIconFile")]
    public string? DayIconFile { get; set; }

    /// <summary>
    ///     The file of the nighttime icon.
    /// </summary>
    [XmlElement("NightIconFile")]
    public string? NightIconFile { get; set; }

    /// <summary>
    ///     The weather phrase for a one line layout.
    /// </summary>
    [XmlElement("OneLineWxPhrase")]
    public string? OneLineWxPhrase { get; set; }

    /// <summary>
    ///     The first line of the two line weather phrase.
    /// </summary>
    [XmlElement("TwoLineWxPhrase1")]
    public string? TwoLineWxPhrase1 { get; set; }

    /// <summary>
    ///     The second line of the two line weather phrase.
    /// </summary>
    [XmlElement("TwoLineWxPhrase2")]
    public string? TwoLineWxPhrase2 { get; set; }

    /// <summary>
    ///     The first line of the three line weather phrase.
    /// </summary>
    [XmlElement("ThreeLineWxPhrase1")]
    public string? ThreeLineWxPhrase1 { get; set; }

    /// <summary>
    ///     The second line of the three line weather phrase.
    /// </summary>
    [XmlElement("ThreeLineWxPhrase2")]
    public string? ThreeLineWxPhrase2 { get; set; }

    /// <summary>
    ///     The third line of the three line weather phrase.
    /// </summary>
    [XmlElement("ThreeLineWxPhrase3")]
    public string? ThreeLineWxPhrase3 { get; set; }

    /// <summary>
    ///     The <c>Qual32Text</c> text.
    /// </summary>
    [XmlElement("Qual32Text")]
    public string? Qual32Text { get; set; }

    /// <summary>
    ///     The <c>Qual50Text</c> text.
    /// </summary>
    [XmlElement("Qual50Text")]
    public string? Qual50Text { get; set; }

    /// <summary>
    ///     The <c>Qual100Text</c> text.
    /// </summary>
    [XmlElement("Qual100Text")]
    public string? Qual100Text { get; set; }
}

/// <summary>
///     The icon and colors for one holiday.
/// </summary>
public sealed class MappingHoliday : ExtensibleElement
{
    /// <summary>
    ///     The date from the <c>date</c> attribute.
    /// </summary>
    [XmlAttribute("date")]
    public string? DateKey { get; set; }

    /// <summary>
    ///     The holiday name.
    /// </summary>
    [XmlElement("Name")]
    public string? Name { get; set; }

    /// <summary>
    ///     The date from the <c>Date</c> element.
    /// </summary>
    [XmlElement("Date")]
    public string? Date { get; set; }

    /// <summary>
    ///     The holiday icon.
    /// </summary>
    [XmlElement("Icon")]
    public string? Icon { get; set; }

    /// <summary>
    ///     The <c>RGBHero</c> color.
    /// </summary>
    [XmlElement("RGBHero")]
    public string? RgbHero { get; set; }

    /// <summary>
    ///     The <c>RGBLogo</c> color.
    /// </summary>
    [XmlElement("RGBLogo")]
    public string? RgbLogo { get; set; }

    /// <summary>
    ///     The <c>RGBIcon</c> color.
    /// </summary>
    [XmlElement("RGBIcon")]
    public string? RgbIcon { get; set; }
}
