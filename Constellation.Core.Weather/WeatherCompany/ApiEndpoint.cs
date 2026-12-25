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

using JetBrains.Annotations;

namespace Constellation.Core.Weather.WeatherCompany;

/// <summary>
///     Describes a Weather Company API endpoint.
/// </summary>
/// <typeparam name="TResponse">The type that the response is deserialized to.</typeparam>
/// <param name="Name">The endpoint name used in logs.</param>
/// <param name="Path">The relative path and query, with <c>{token}</c> placeholders.</param>
/// <param name="Format">The format of the response body.</param>
/// <param name="Lifetime">The time for which responses are cached.</param>
/// <remarks>The path must include a query string because the API key is appended as a further parameter.</remarks>
public sealed record ApiEndpoint<[UsedImplicitly] TResponse>(string Name, string Path, ApiFormat Format, TimeSpan Lifetime)
    where TResponse : class;
