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
///     The metadata of a <see cref="GeocodeEndpoints" /> response.
/// </summary>
public class GeocodeMetadata : ExtensibleElement
{
    /// <summary>
    ///     The language of the response.
    /// </summary>
    [XmlElement("language")]
    public string? Language { get; set; }

    /// <summary>
    ///     The transaction identifier reported by the API.
    /// </summary>
    [XmlElement("transaction_id")]
    public string? TransactionId { get; set; }

    /// <summary>
    ///     The version reported by the API.
    /// </summary>
    [XmlElement("version")]
    public string? Version { get; set; }

    /// <summary>
    ///     The location identifier reported by the API.
    /// </summary>
    [XmlElement("location_id")]
    public string? LocationId { get; set; }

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
    ///     The unit system of the response.
    /// </summary>
    [XmlElement("units")]
    public string? Units { get; set; }

    /// <summary>
    ///     The GMT expiration time as an epoch timestamp.
    /// </summary>
    [XmlElement("expire_time_gmt")]
    public string? ExpireTime { get; set; }

    /// <summary>
    ///     The status code reported by the API.
    /// </summary>
    [XmlElement("status_code")]
    public string? StatusCode { get; set; }
}
