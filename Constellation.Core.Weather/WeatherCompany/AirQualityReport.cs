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
///     An air quality report for an area.
/// </summary>
public sealed class AirQualityReport : ExtensibleElement
{
    /// <summary>
    ///     The record class reported by the API.
    /// </summary>
    [XmlElement("class")]
    public string? Class { get; set; }

    /// <summary>
    ///     The key reported by the API.
    /// </summary>
    [XmlElement("key")]
    public string? Key { get; set; }

    /// <summary>
    ///     The area identifier.
    /// </summary>
    [XmlElement("area_id")]
    public string? AreaId { get; set; }

    /// <summary>
    ///     The area name.
    /// </summary>
    [XmlElement("area_name")]
    public string? AreaName { get; set; }

    /// <summary>
    ///     The state code.
    /// </summary>
    [XmlElement("state_cd")]
    public string? StateCode { get; set; }

    /// <summary>
    ///     The country code.
    /// </summary>
    [XmlElement("country_cd")]
    public string? CountryCode { get; set; }

    /// <summary>
    ///     The latitude.
    /// </summary>
    [XmlElement("latitude")]
    public string? Latitude { get; set; }

    /// <summary>
    ///     The longitude.
    /// </summary>
    [XmlElement("longitude")]
    public string? Longitude { get; set; }

    /// <summary>
    ///     The source of the report.
    /// </summary>
    [XmlElement("source")]
    public string? Source { get; set; }

    /// <summary>
    ///     The date of the report.
    /// </summary>
    [XmlElement("rpt_dt")]
    public string? ReportDate { get; set; }

    /// <summary>
    ///     The local time at which the report is valid, starting with a <c>yyyy-MM-dd</c> date.
    /// </summary>
    [XmlElement("valid_time_lap")]
    public string? ValidTimeLocal { get; set; }

    /// <summary>
    ///     The GMT time at which the report was processed.
    /// </summary>
    [XmlElement("process_time_gmt")]
    public string? ProcessTime { get; set; }

    /// <summary>
    ///     The action day indicator.
    /// </summary>
    [XmlElement("action_day_ind")]
    public string? ActionDayIndicator { get; set; }

    /// <summary>
    ///     The comment attached to the report.
    /// </summary>
    [XmlElement("air_quality_cmnt")]
    public string? Comment { get; set; }

    /// <summary>
    ///     The data type of the report, which forms part of the record key.
    /// </summary>
    [XmlElement("data_type")]
    public string? DataType { get; set; }

    /// <summary>
    ///     The air quality for each pollutant.
    /// </summary>
    [XmlArray("pollutants")]
    [XmlArrayItem("pollutantinfo")]
    public AirQualityPollutant[]? Pollutants { get; set; }
}
