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

using System.Xml;
using System.Xml.Serialization;
using JetBrains.Annotations;

namespace Constellation.Core.Weather.Records;

/// <summary>
///     An XML element that keeps child elements it does not map.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithInheritors | ImplicitUseTargetFlags.WithMembers)]
public abstract class ExtensibleElement
{
    /// <summary>
    ///     The child elements that have no matching property.
    /// </summary>
    /// <remarks>These elements are written back when the object is serialized.</remarks>
    [XmlAnyElement]
    public XmlElement[]? Unmapped { get; set; }
}
