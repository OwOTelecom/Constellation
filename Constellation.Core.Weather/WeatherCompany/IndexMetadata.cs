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
///     The metadata of an <see cref="IndexResponse" />.
/// </summary>
public sealed class IndexMetadata : ExtensibleElement
{
    /// <summary>
    ///     The language of the response.
    /// </summary>
    [XmlElement("language")]
    public string? Language { get; set; }

    /// <summary>
    ///     The transaction identifier reported by the API.
    /// </summary>
    [XmlElement("transactionId")]
    public string? TransactionId { get; set; }

    /// <summary>
    ///     The version reported by the API.
    /// </summary>
    [XmlElement("version")]
    public string? Version { get; set; }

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
    ///     The GMT expiration time as an epoch timestamp.
    /// </summary>
    [XmlElement("expireTimeGmt")]
    public string? ExpireTimeGmt { get; set; }

    /// <summary>
    ///     The status code reported by the API.
    /// </summary>
    [XmlElement("statusCode")]
    public string? StatusCode { get; set; }
}
