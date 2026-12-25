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
using Constellation.Core.Weather.Records;

namespace Constellation.Core.Weather.WeatherCompany;

/// <summary>
///     The forecast for the day or night part of a <see cref="DailyForecastDay" />.
/// </summary>
public sealed class DailyForecastDaypart : ExtensibleElement
{
    /// <summary>
    ///     The time at which the forecast becomes valid.
    /// </summary>
    [XmlElement("fcst_valid")]
    public string? ValidTime { get; set; }

    /// <summary>
    ///     The local time at which the forecast becomes valid.
    /// </summary>
    [XmlElement("fcst_valid_local")]
    public string? ValidTimeLocal { get; set; }

    /// <summary>
    ///     The day or night indicator.
    /// </summary>
    [XmlElement("day_ind")]
    public string? DayIndicator { get; set; }

    /// <summary>
    ///     The thunder level, serialized as <c>thunder_enum</c>.
    /// </summary>
    [XmlElement("thunder_enum")]
    public string? ThunderEnum { get; set; }

    /// <summary>
    ///     The name of the daypart.
    /// </summary>
    [XmlElement("daypart_name")]
    public string? DaypartName { get; set; }

    /// <summary>
    ///     The long name of the daypart.
    /// </summary>
    [XmlElement("long_daypart_name")]
    public string? LongDaypartName { get; set; }

    /// <summary>
    ///     The alternate name of the daypart.
    /// </summary>
    [XmlElement("alt_daypart_name")]
    public string? AltDaypartName { get; set; }

    /// <summary>
    ///     The phrase for the thunder level.
    /// </summary>
    [XmlElement("thunder_enum_phrase")]
    public string? ThunderEnumPhrase { get; set; }

    /// <summary>
    ///     The forecast number, serialized as <c>num</c>.
    /// </summary>
    [XmlElement("num")]
    public string? Number { get; set; }

    /// <summary>
    ///     The temperature.
    /// </summary>
    [XmlElement("temp")]
    public string? Temperature { get; set; }

    /// <summary>
    ///     The heat index.
    /// </summary>
    [XmlElement("hi")]
    public string? HeatIndex { get; set; }

    /// <summary>
    ///     The wind chill.
    /// </summary>
    [XmlElement("wc")]
    public string? WindChill { get; set; }

    /// <summary>
    ///     The chance of precipitation, serialized as <c>pop</c>.
    /// </summary>
    [XmlElement("pop")]
    public string? PrecipChance { get; set; }

    /// <summary>
    ///     The extended weather icon code.
    /// </summary>
    [XmlElement("icon_extd")]
    public string? ExtendedIconCode { get; set; }

    /// <summary>
    ///     The weather icon code.
    /// </summary>
    [XmlElement("icon_code")]
    public string? IconCode { get; set; }

    /// <summary>
    ///     The raw <c>wxman</c> value.
    /// </summary>
    [XmlElement("wxman")]
    public string? Wxman { get; set; }

    /// <summary>
    ///     The 12 character weather phrase.
    /// </summary>
    [XmlElement("phrase_12char")]
    public string? Phrase12Char { get; set; }

    /// <summary>
    ///     The 22 character weather phrase.
    /// </summary>
    [XmlElement("phrase_22char")]
    public string? Phrase22Char { get; set; }

    /// <summary>
    ///     The 32 character weather phrase.
    /// </summary>
    [XmlElement("phrase_32char")]
    public string? Phrase32Char { get; set; }

    /// <summary>
    ///     The first part of the split weather phrase.
    /// </summary>
    [XmlElement("subphrase_pt1")]
    public string? SubphrasePt1 { get; set; }

    /// <summary>
    ///     The second part of the split weather phrase.
    /// </summary>
    [XmlElement("subphrase_pt2")]
    public string? SubphrasePt2 { get; set; }

    /// <summary>
    ///     The third part of the split weather phrase.
    /// </summary>
    [XmlElement("subphrase_pt3")]
    public string? SubphrasePt3 { get; set; }

    /// <summary>
    ///     The precipitation type.
    /// </summary>
    [XmlElement("precip_type")]
    public string? PrecipType { get; set; }

    /// <summary>
    ///     The relative humidity.
    /// </summary>
    [XmlElement("rh")]
    public string? RelativeHumidity { get; set; }

    /// <summary>
    ///     The wind speed.
    /// </summary>
    [XmlElement("wspd")]
    public string? WindSpeed { get; set; }

    /// <summary>
    ///     The wind direction.
    /// </summary>
    [XmlElement("wdir")]
    public string? WindDirection { get; set; }

    /// <summary>
    ///     The cardinal wind direction.
    /// </summary>
    [XmlElement("wdir_cardinal")]
    public string? WindCardinal { get; set; }

    /// <summary>
    ///     The cloud value, serialized as <c>clds</c>.
    /// </summary>
    [XmlElement("clds")]
    public string? Clouds { get; set; }

    /// <summary>
    ///     The phrase describing the chance of precipitation.
    /// </summary>
    [XmlElement("pop_phrase")]
    public string? PrecipChancePhrase { get; set; }

    /// <summary>
    ///     The phrase describing the temperature.
    /// </summary>
    [XmlElement("temp_phrase")]
    public string? TemperaturePhrase { get; set; }

    /// <summary>
    ///     The phrase describing the accumulation.
    /// </summary>
    [XmlElement("accumulation_phrase")]
    public string? AccumulationPhrase { get; set; }

    /// <summary>
    ///     The phrase describing the wind.
    /// </summary>
    [XmlElement("wind_phrase")]
    public string? WindPhrase { get; set; }

    /// <summary>
    ///     The short forecast text.
    /// </summary>
    [XmlElement("shortcast")]
    public string? Shortcast { get; set; }

    /// <summary>
    ///     The narrative forecast text.
    /// </summary>
    [XmlElement("narrative")]
    public string? Narrative { get; set; }

    /// <summary>
    ///     The forecast precipitation amount, serialized as <c>qpf</c>.
    /// </summary>
    [XmlElement("qpf")]
    public string? PrecipAmount { get; set; }

    /// <summary>
    ///     The forecast snow amount, serialized as <c>snow_qpf</c>.
    /// </summary>
    [XmlElement("snow_qpf")]
    public string? SnowAmount { get; set; }

    /// <summary>
    ///     The forecast snow range.
    /// </summary>
    [XmlElement("snow_range")]
    public string? SnowRange { get; set; }

    /// <summary>
    ///     The phrase describing the forecast snow.
    /// </summary>
    [XmlElement("snow_phrase")]
    public string? SnowPhrase { get; set; }

    /// <summary>
    ///     The snow code.
    /// </summary>
    [XmlElement("snow_code")]
    public string? SnowCode { get; set; }

    /// <summary>
    ///     The key used for vocal narration.
    /// </summary>
    [XmlElement("vocal_key")]
    public string? VocalKey { get; set; }

    /// <summary>
    ///     The code of the forecast qualifier.
    /// </summary>
    [XmlElement("qualifier_code")]
    public string? QualifierCode { get; set; }

    /// <summary>
    ///     The forecast qualifier text.
    /// </summary>
    [XmlElement("qualifier")]
    public string? Qualifier { get; set; }

    /// <summary>
    ///     The raw UV index.
    /// </summary>
    [XmlElement("uv_index_raw")]
    public string? UvIndexRaw { get; set; }

    /// <summary>
    ///     The UV index.
    /// </summary>
    [XmlElement("uv_index")]
    public string? UvIndex { get; set; }

    /// <summary>
    ///     The UV warning value.
    /// </summary>
    [XmlElement("uv_warning")]
    public string? UvWarning { get; set; }

    /// <summary>
    ///     The description of the UV index.
    /// </summary>
    [XmlElement("uv_desc")]
    public string? UvDescription { get; set; }

    /// <summary>
    ///     The golf index.
    /// </summary>
    [XmlElement("golf_index")]
    public string? GolfIndex { get; set; }

    /// <summary>
    ///     The category of the golf index.
    /// </summary>
    [XmlElement("golf_category")]
    public string? GolfCategory { get; set; }
}
