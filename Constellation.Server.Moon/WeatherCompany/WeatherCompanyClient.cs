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

using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xml.Serialization;
using Constellation.Core.Database.Entities;
using Constellation.Core.Weather.WeatherCompany;
using Constellation.Server.Moon.Configuration;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Constellation.Server.Moon.WeatherCompany;

/// <summary>
///     Requests and caches data from The Weather Company API.
/// </summary>
/// <param name="http">The HTTP client used for requests.</param>
/// <param name="cache">Caches responses for the lifetime of their endpoint.</param>
/// <param name="options">The configured options.</param>
public sealed class WeatherCompanyClient(HttpClient http, IMemoryCache cache, IOptions<MoonOptions> options)
{
    private static readonly ILogger Log = Serilog.Log.ForContext<WeatherCompanyClient>();

    private static readonly ConcurrentDictionary<Type, XmlSerializer> Serializers = new();

    /// <summary>
    ///     Requests an endpoint for many locations in parallel.
    /// </summary>
    /// <param name="endpoint">The endpoint to request.</param>
    /// <param name="locations">The locations to request. Those without coordinates are skipped.</param>
    /// <param name="cancellationToken">Cancels the requests.</param>
    /// <typeparam name="TResponse">The API response type.</typeparam>
    /// <returns>The locations that have data, in their original order, with their responses.</returns>
    public async Task<IReadOnlyList<(Location Location, TResponse Response)>> GetAllAsync<TResponse>
        (ApiEndpoint<TResponse> endpoint, IReadOnlyList<Location> locations, CancellationToken cancellationToken)
        where TResponse : class
    {
        TResponse?[] responses = new TResponse?[locations.Count];
        await Parallel.ForAsync(0, locations.Count, new ParallelOptions
        {
            CancellationToken      = cancellationToken,
            MaxDegreeOfParallelism = options.Value.MaxConcurrentRequests,
        }, async (i, token) =>
        {
            if (locations[i] is { Lat: not null, Long: not null } location)
                responses[i] = await this.GetAsync(endpoint, Tokens(location), token);
        });

        return [.. locations.Zip(responses).Where(pair => pair.Second is not null).Select(pair => (pair.First, pair.Second!))];
    }

    /// <summary>
    ///     Requests an endpoint without telling failures and missing data apart.
    /// </summary>
    /// <param name="endpoint">The endpoint to request.</param>
    /// <param name="tokens">The values for the placeholders in the endpoint path.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <typeparam name="TResponse">The API response type.</typeparam>
    /// <returns>The response, or <see langword="null" /> when the request failed or the API had no data.</returns>
    public async Task<TResponse?> GetAsync<TResponse>
    (
        ApiEndpoint<TResponse> endpoint,
        IReadOnlyDictionary<string, string> tokens,
        CancellationToken cancellationToken
    ) where TResponse : class => (await this.TryGetAsync(endpoint, tokens, cancellationToken)).Data;

    /// <summary>
    ///     Requests an endpoint, or returns its cached response.
    /// </summary>
    /// <param name="endpoint">The endpoint to request.</param>
    /// <param name="tokens">The values for the placeholders in the endpoint path.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <typeparam name="TResponse">The API response type.</typeparam>
    /// <returns>The outcome of the request. A response without content counts as a success without data.</returns>
    /// <remarks>Request and parsing failures are logged and not thrown.</remarks>
    public async Task<ApiResult<TResponse>> TryGetAsync<TResponse>
    (
        ApiEndpoint<TResponse> endpoint,
        IReadOnlyDictionary<string, string> tokens,
        CancellationToken cancellationToken
    ) where TResponse : class
    {
        MoonOptions moon = options.Value;
        StringBuilder path = new(endpoint.Path);
        path.Replace("{language}", Uri.EscapeDataString(moon.Language)).Replace("{units}", Uri.EscapeDataString(moon.Units));
        foreach ((string token, string value) in tokens) path.Replace($"{{{token}}}", Uri.EscapeDataString(value));
        string resource = path.ToString();
        if (cache.TryGetValue(resource, out TResponse? cached))
            return new ApiResult<TResponse>(true, cached);

        try
        {
            string url = $"{moon.ApiUrl.TrimEnd('/')}/{resource}&apiKey={Uri.EscapeDataString(moon.ApiKey)}";
            using HttpResponseMessage response =
                await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.NotFound)
                return new ApiResult<TResponse>(true,
                    cache.Set(resource, await ReadAsync(endpoint, response, cancellationToken), endpoint.Lifetime));

            Log.Warning("{Endpoint} returned {StatusCode} for {Resource}", endpoint.Name, (int)response.StatusCode,
                resource);
            return default;
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or JsonException or XmlException
                                              or InvalidOperationException ||
                                          exception is OperationCanceledException &&
                                          !cancellationToken.IsCancellationRequested)
        {
            Log.Warning(exception, "Could not get {Endpoint} for {Resource}", endpoint.Name, resource);
            return default;
        }
    }

    /// <summary>
    ///     Creates the path tokens for the coordinates of a location.
    /// </summary>
    /// <param name="location">The location, which must have coordinates.</param>
    /// <returns>The <c>lat</c> and <c>long</c> tokens.</returns>
    public static Dictionary<string, string> Tokens(Location location) => new()
    {
        ["lat"]  = location.Lat!.Value.ToString(CultureInfo.InvariantCulture),
        ["long"] = location.Long!.Value.ToString(CultureInfo.InvariantCulture),
    };

    private static TResponse? Deserialize<TResponse>(ApiFormat format, byte[] content) where TResponse : class
    {
        if (format == ApiFormat.Json) return JsonSerializer.Deserialize<TResponse>(content, JsonSerializerOptions.Web);

        using MemoryStream stream = new(content, false);
        using XmlReader reader = XmlReader.Create(stream);
        return (TResponse?)Serializers.GetOrAdd(typeof(TResponse), type => new XmlSerializer(type)).Deserialize(reader);
    }

    private static async Task<TResponse?> ReadAsync<TResponse>
        (ApiEndpoint<TResponse> endpoint, HttpResponseMessage response, CancellationToken cancellationToken)
        where TResponse : class
    {
        if (response.StatusCode is HttpStatusCode.NoContent or HttpStatusCode.NotFound) return null;

        byte[] content = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        return content.Length > 0
            ? Deserialize<TResponse>(endpoint.Format, content)
            : null;
    }
}
