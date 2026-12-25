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
///     The forecast for one day.
/// </summary>
public sealed class DailyForecastDay : ExtensibleElement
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
    ///     The maximum temperature.
    /// </summary>
    [XmlElement("max_temp")]
    public string? MaxTemperature { get; set; }

    /// <summary>
    ///     The minimum temperature.
    /// </summary>
    [XmlElement("min_temp")]
    public string? MinTemperature { get; set; }

    /// <summary>
    ///     The TorCon value.
    /// </summary>
    [XmlElement("torcon")]
    public string? TorCon { get; set; }

    /// <summary>
    ///     The StormCon value.
    /// </summary>
    [XmlElement("stormcon")]
    public string? StormCon { get; set; }

    /// <summary>
    ///     The forecast blurb.
    /// </summary>
    [XmlElement("blurb")]
    public string? Blurb { get; set; }

    /// <summary>
    ///     The author of the blurb.
    /// </summary>
    [XmlElement("blurb_author")]
    public string? BlurbAuthor { get; set; }

    /// <summary>
    ///     The day of the lunar phase.
    /// </summary>
    [XmlElement("lunar_phase_day")]
    public string? LunarPhaseDay { get; set; }

    /// <summary>
    ///     The day of the week.
    /// </summary>
    [XmlElement("dow")]
    public string? DayOfWeek { get; set; }

    /// <summary>
    ///     The lunar phase.
    /// </summary>
    [XmlElement("lunar_phase")]
    public string? LunarPhase { get; set; }

    /// <summary>
    ///     The code of the lunar phase.
    /// </summary>
    [XmlElement("lunar_phase_code")]
    public string? LunarPhaseCode { get; set; }

    /// <summary>
    ///     The sunrise time.
    /// </summary>
    [XmlElement("sunrise")]
    public string? Sunrise { get; set; }

    /// <summary>
    ///     The sunset time.
    /// </summary>
    [XmlElement("sunset")]
    public string? Sunset { get; set; }

    /// <summary>
    ///     The moonrise time.
    /// </summary>
    [XmlElement("moonrise")]
    public string? Moonrise { get; set; }

    /// <summary>
    ///     The moonset time.
    /// </summary>
    [XmlElement("moonset")]
    public string? Moonset { get; set; }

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
    ///     The forecast for the night.
    /// </summary>
    [XmlElement("night")]
    public DailyForecastDaypart? Night { get; set; }

    /// <summary>
    ///     The forecast for the daytime.
    /// </summary>
    [XmlElement("day")]
    public DailyForecastDaypart? Day { get; set; }
}
