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

namespace Constellation.Server.Moon.WeatherCompany;

/// <summary>
///     The outcome of an API request.
/// </summary>
/// <param name="Success">Whether the API gave a usable answer.</param>
/// <param name="Data">The response, or <see langword="null" /> when the request failed or the API had no data.</param>
/// <typeparam name="TResponse">The API response type.</typeparam>
public readonly record struct ApiResult<TResponse>(bool Success, TResponse? Data) where TResponse : class;
