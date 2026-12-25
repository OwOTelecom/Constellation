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
///     The forecast for one hour.
/// </summary>
public sealed class HourlyForecastHour : ExtensibleElement
{
    /// <summary>
    ///     The record class reported by the API.
    /// </summary>
    [XmlElement("class")]
    public string? Class { get; set; }

    /// <summary>
    ///     The GMT expiration time as an epoch timestamp.
    /// </summary>
    [XmlElement("expire_time_gmt")]
    public string? ExpireTime { get; set; }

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
    ///     The forecast number, serialized as <c>num</c>.
    /// </summary>
    [XmlElement("num")]
    public string? Number { get; set; }

    /// <summary>
    ///     The day or night indicator.
    /// </summary>
    [XmlElement("day_ind")]
    public string? DayIndicator { get; set; }

    /// <summary>
    ///     The temperature.
    /// </summary>
    [XmlElement("temp")]
    public string? Temperature { get; set; }

    /// <summary>
    ///     The dew point.
    /// </summary>
    [XmlElement("dewpt")]
    public string? DewPoint { get; set; }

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
    ///     The feels-like temperature.
    /// </summary>
    [XmlElement("feels_like")]
    public string? FeelsLike { get; set; }

    /// <summary>
    ///     The extended weather icon code.
    /// </summary>
    [XmlElement("icon_extd")]
    public string? ExtendedIconCode { get; set; }

    /// <summary>
    ///     The raw <c>wxman</c> value.
    /// </summary>
    [XmlElement("wxman")]
    public string? Wxman { get; set; }

    /// <summary>
    ///     The weather icon code.
    /// </summary>
    [XmlElement("icon_code")]
    public string? IconCode { get; set; }

    /// <summary>
    ///     The day of the week.
    /// </summary>
    [XmlElement("dow")]
    public string? DayOfWeek { get; set; }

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
    ///     The chance of precipitation, serialized as <c>pop</c>.
    /// </summary>
    [XmlElement("pop")]
    public string? PrecipChance { get; set; }

    /// <summary>
    ///     The precipitation type.
    /// </summary>
    [XmlElement("precip_type")]
    public string? PrecipType { get; set; }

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
    ///     The wind gust speed.
    /// </summary>
    [XmlElement("gust")]
    public string? Gust { get; set; }

    /// <summary>
    ///     The cloud value, serialized as <c>clds</c>.
    /// </summary>
    [XmlElement("clds")]
    public string? Clouds { get; set; }

    /// <summary>
    ///     The visibility.
    /// </summary>
    [XmlElement("vis")]
    public string? Visibility { get; set; }

    /// <summary>
    ///     The mean sea level pressure.
    /// </summary>
    [XmlElement("mslp")]
    public string? SeaLevelPressure { get; set; }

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

    /// <summary>
    ///     The <c>severity</c> value of the forecast.
    /// </summary>
    [XmlElement("severity")]
    public string? Severity { get; set; }
}
