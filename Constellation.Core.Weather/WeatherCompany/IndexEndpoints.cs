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

namespace Constellation.Core.Weather.WeatherCompany;

/// <summary>
///     The Weather Company endpoints for 7 day lifestyle index forecasts.
/// </summary>
public static class IndexEndpoints
{
    /// <summary>
    ///     The endpoint for the aches and pains index forecast.
    /// </summary>
    public static readonly ApiEndpoint<AchesAndPainsResponse> AchesAndPains =
        Create<AchesAndPainsResponse>("AchesAndPains", "achePain/daypart");

    /// <summary>
    ///     The endpoint for the breathing index forecast.
    /// </summary>
    public static readonly ApiEndpoint<BreathingResponse> Breathing =
        Create<BreathingResponse>("Breathing", "breathing/daypart");

    /// <summary>
    ///     The endpoint for the dry skin index forecast.
    /// </summary>
    public static readonly ApiEndpoint<DrySkinResponse> DrySkin =
        Create<DrySkinResponse>("DrySkin", "drySkin/daypart");

    /// <summary>
    ///     The endpoint for the heating and cooling index forecast.
    /// </summary>
    public static readonly ApiEndpoint<HeatingAndCoolingResponse> HeatingAndCooling =
        Create<HeatingAndCoolingResponse>("HeatingAndCooling", "heatCool/daypart");

    /// <summary>
    ///     The endpoint for the mosquito activity index forecast.
    /// </summary>
    public static readonly ApiEndpoint<MosquitoActivityResponse> MosquitoActivity =
        Create<MosquitoActivityResponse>("MosquitoActivity", "mosquito/daily");
    /// <summary>
    ///     The endpoint for the watering needs index forecast.
    /// </summary>
    public static readonly ApiEndpoint<WateringNeedsResponse> WateringNeeds =
        Create<WateringNeedsResponse>("WateringNeeds", "wateringNeeds/daypart");
    /// <summary>
    ///     The endpoint for the pollen forecast.
    /// </summary>
    public static readonly ApiEndpoint<PollenForecastResponse> PollenForecast =
        Create<PollenForecastResponse>("PollenForecast", "pollen/daypart");

    private static ApiEndpoint<TResponse> Create<TResponse>(string name, string index) where TResponse : IndexResponse => new(
        name, $"v2/indices/{index}/7day?geocode={{lat}},{{long}}&language={{language}}&format=xml", ApiFormat.Xml,
        TimeSpan.FromHours(1));
}
