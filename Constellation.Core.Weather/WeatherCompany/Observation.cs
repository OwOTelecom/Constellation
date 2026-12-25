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
///     The weather observed at a point in time.
/// </summary>
public sealed class Observation : ExtensibleElement
{
    /// <summary>
    ///     The record class reported by the API.
    /// </summary>
    [XmlElement("class")]
    public string? Class { get; set; }

    /// <summary>
    ///     The GMT expiration time.
    /// </summary>
    [XmlElement("expire_time_gmt")]
    public string? ExpireTime { get; set; }

    /// <summary>
    ///     The observation time as an epoch timestamp.
    /// </summary>
    [XmlElement("obs_time")]
    public string? ObsTime { get; set; }

    /// <summary>
    ///     The local observation time.
    /// </summary>
    [XmlElement("obs_time_local")]
    public string? ObsTimeLocal { get; set; }

    /// <summary>
    ///     The wind direction.
    /// </summary>
    [XmlElement("wdir")]
    public string? WindDirection { get; set; }

    /// <summary>
    ///     The weather icon code.
    /// </summary>
    [XmlElement("icon_code")]
    public string? IconCode { get; set; }

    /// <summary>
    ///     The extended weather icon code.
    /// </summary>
    [XmlElement("icon_extd")]
    public string? ExtendedIconCode { get; set; }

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
    ///     The day or night indicator.
    /// </summary>
    [XmlElement("day_ind")]
    public string? DayIndicator { get; set; }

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
    ///     The raw <c>wxman</c> value.
    /// </summary>
    [XmlElement("wxman")]
    public string? Wxman { get; set; }

    /// <summary>
    ///     The code of the observation qualifier.
    /// </summary>
    [XmlElement("obs_qualifier_code")]
    public string? ObsQualifierCode { get; set; }

    /// <summary>
    ///     The code of the pressure trend.
    /// </summary>
    [XmlElement("ptend_code")]
    public string? PressureTrendCode { get; set; }

    /// <summary>
    ///     The day of the week.
    /// </summary>
    [XmlElement("dow")]
    public string? DayOfWeek { get; set; }

    /// <summary>
    ///     The cardinal wind direction.
    /// </summary>
    [XmlElement("wdir_cardinal")]
    public string? WindCardinal { get; set; }

    /// <summary>
    ///     The description of the UV index.
    /// </summary>
    [XmlElement("uv_desc")]
    public string? UvDescription { get; set; }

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
    ///     The description of the pressure trend.
    /// </summary>
    [XmlElement("ptend_desc")]
    public string? PressureTrend { get; set; }

    /// <summary>
    ///     The sky cover.
    /// </summary>
    [XmlElement("sky_cover")]
    public string? SkyCover { get; set; }

    /// <summary>
    ///     The cloud value, serialized as <c>clds</c>.
    /// </summary>
    [XmlElement("clds")]
    public string? Clouds { get; set; }

    /// <summary>
    ///     The severity of the observation qualifier.
    /// </summary>
    [XmlElement("obs_qualifier_severity")]
    public string? ObsQualifierSeverity { get; set; }

    /// <summary>
    ///     The key used for vocal narration.
    /// </summary>
    [XmlElement("vocal_key")]
    public string? VocalKey { get; set; }

    /// <summary>
    ///     The measurements, in whichever unit system the response used.
    /// </summary>
    /// <remarks>
    ///     The other unit system properties assign to this one, so output always uses the <c>imperial</c> element.
    /// </remarks>
    [XmlElement("imperial")]
    public ObservationMeasurements? Imperial { get; set; }

    /// <summary>
    ///     The <c>metric</c> measurements, stored in <see cref="Imperial" /> when set.
    /// </summary>
    /// <remarks>Always reads as <see langword="null" />.</remarks>
    [XmlElement("metric")]
    public ObservationMeasurements? Metric
    {
        get => null;
        set => this.Imperial = value;
    }

    /// <summary>
    ///     The <c>metric_si</c> measurements, stored in <see cref="Imperial" /> when set.
    /// </summary>
    /// <remarks>Always reads as <see langword="null" />.</remarks>
    [XmlElement("metric_si")]
    public ObservationMeasurements? MetricSi
    {
        get => null;
        set => this.Imperial = value;
    }

    /// <summary>
    ///     The <c>uk_hybrid</c> measurements, stored in <see cref="Imperial" /> when set.
    /// </summary>
    /// <remarks>Always reads as <see langword="null" />.</remarks>
    [XmlElement("uk_hybrid")]
    public ObservationMeasurements? UkHybrid
    {
        get => null;
        set => this.Imperial = value;
    }
}
