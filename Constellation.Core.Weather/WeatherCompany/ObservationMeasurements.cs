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
///     The measured values of an <see cref="Observation" /> in one unit system.
/// </summary>
public sealed class ObservationMeasurements : ExtensibleElement
{
    /// <summary>
    ///     The wind speed.
    /// </summary>
    [XmlElement("wspd")]
    public string? WindSpeed { get; set; }

    /// <summary>
    ///     The wind gust speed.
    /// </summary>
    [XmlElement("gust")]
    public string? Gust { get; set; }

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
    ///     The altimeter setting.
    /// </summary>
    [XmlElement("altimeter")]
    public string? Altimeter { get; set; }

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
    ///     The relative humidity.
    /// </summary>
    [XmlElement("rh")]
    public string? RelativeHumidity { get; set; }

    /// <summary>
    ///     The wind chill.
    /// </summary>
    [XmlElement("wc")]
    public string? WindChill { get; set; }

    /// <summary>
    ///     The heat index.
    /// </summary>
    [XmlElement("hi")]
    public string? HeatIndex { get; set; }

    /// <summary>
    ///     The temperature change over 24 hours.
    /// </summary>
    [XmlElement("temp_change_24hour")]
    public string? TemperatureChange24Hour { get; set; }

    /// <summary>
    ///     The maximum temperature over 24 hours.
    /// </summary>
    [XmlElement("temp_max_24hour")]
    public string? TemperatureMax24Hour { get; set; }

    /// <summary>
    ///     The minimum temperature over 24 hours.
    /// </summary>
    [XmlElement("temp_min_24hour")]
    public string? TemperatureMin24Hour { get; set; }

    /// <summary>
    ///     The pressure change.
    /// </summary>
    [XmlElement("pchange")]
    public string? PressureChange { get; set; }

    /// <summary>
    ///     The feels-like temperature.
    /// </summary>
    [XmlElement("feels_like")]
    public string? FeelsLike { get; set; }

    /// <summary>
    ///     The snowfall over 1 hour.
    /// </summary>
    [XmlElement("snow_1hour")]
    public string? Snow1Hour { get; set; }

    /// <summary>
    ///     The snowfall over 6 hours.
    /// </summary>
    [XmlElement("snow_6hour")]
    public string? Snow6Hour { get; set; }

    /// <summary>
    ///     The snowfall over 24 hours.
    /// </summary>
    [XmlElement("snow_24hour")]
    public string? Snow24Hour { get; set; }

    /// <summary>
    ///     The snowfall for the month to date.
    /// </summary>
    [XmlElement("snow_mtd")]
    public string? SnowMtd { get; set; }

    /// <summary>
    ///     The snowfall for the season.
    /// </summary>
    [XmlElement("snow_season")]
    public string? SnowSeason { get; set; }

    /// <summary>
    ///     The snowfall for the year to date.
    /// </summary>
    [XmlElement("snow_ytd")]
    public string? SnowYtd { get; set; }

    /// <summary>
    ///     The snowfall over 2 days.
    /// </summary>
    [XmlElement("snow_2day")]
    public string? Snow2Day { get; set; }

    /// <summary>
    ///     The snowfall over 3 days.
    /// </summary>
    [XmlElement("snow_3day")]
    public string? Snow3Day { get; set; }

    /// <summary>
    ///     The snowfall over 7 days.
    /// </summary>
    [XmlElement("snow_7day")]
    public string? Snow7Day { get; set; }

    /// <summary>
    ///     The cloud ceiling.
    /// </summary>
    [XmlElement("ceiling")]
    public string? Ceiling { get; set; }

    /// <summary>
    ///     The precipitation over 1 hour.
    /// </summary>
    [XmlElement("precip_1hour")]
    public string? Precip1Hour { get; set; }

    /// <summary>
    ///     The precipitation over 6 hours.
    /// </summary>
    [XmlElement("precip_6hour")]
    public string? Precip6Hour { get; set; }

    /// <summary>
    ///     The precipitation over 24 hours.
    /// </summary>
    [XmlElement("precip_24hour")]
    public string? Precip24Hour { get; set; }

    /// <summary>
    ///     The precipitation for the month to date.
    /// </summary>
    [XmlElement("precip_mtd")]
    public string? PrecipMtd { get; set; }

    /// <summary>
    ///     The precipitation for the year to date.
    /// </summary>
    [XmlElement("precip_ytd")]
    public string? PrecipYtd { get; set; }

    /// <summary>
    ///     The precipitation over 2 days.
    /// </summary>
    [XmlElement("precip_2day")]
    public string? Precip2Day { get; set; }

    /// <summary>
    ///     The precipitation over 3 days.
    /// </summary>
    [XmlElement("precip_3day")]
    public string? Precip3Day { get; set; }

    /// <summary>
    ///     The precipitation over 7 days.
    /// </summary>
    [XmlElement("precip_7day")]
    public string? Precip7Day { get; set; }

    /// <summary>
    ///     The 100 character observation qualifier text.
    /// </summary>
    [XmlElement("obs_qualifier_100char")]
    public string? ObsQualifier100Char { get; set; }

    /// <summary>
    ///     The 50 character observation qualifier text.
    /// </summary>
    [XmlElement("obs_qualifier_50char")]
    public string? ObsQualifier50Char { get; set; }

    /// <summary>
    ///     The 32 character observation qualifier text.
    /// </summary>
    [XmlElement("obs_qualifier_32char")]
    public string? ObsQualifier32Char { get; set; }
}
