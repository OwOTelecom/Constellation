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

using System.Net;
using Constellation.Core.Database.Entities;
using Constellation.Core.Weather.Records;
using Constellation.Core.Weather.WeatherCompany;
using Constellation.Server.Moon.Alerts;
using Constellation.Server.Moon.Configuration;
using Constellation.Server.Moon.Delivery;
using Constellation.Server.Moon.Locations;
using Constellation.Server.Moon.Sources;
using Constellation.Server.Moon.WeatherCompany;
using Microsoft.Extensions.DependencyInjection;

namespace Constellation.Server.Moon;

/// <summary>
///     Registers the Moon services.
/// </summary>
public static class MoonServiceCollectionExtensions
{
    /// <param name="services">The collection to add the services to.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the Moon options, record sources and delivery service.
        /// </summary>
        /// <remarks>An <see cref="IStarGateway" /> must be registered separately.</remarks>
        public void AddMoon()
        {
            services.AddOptions<MoonOptions>()
                .BindConfiguration("Moon")
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddMemoryCache();
            services.AddHttpClient<WeatherCompanyClient>()
                .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
                {
                    AutomaticDecompression   = DecompressionMethods.All,
                    PooledConnectionLifetime = TimeSpan.FromMinutes(2),
                })
                .SetHandlerLifetime(Timeout.InfiniteTimeSpan)
                .RemoveAllLoggers();

            services.AddSingleton<LocationImporter>();
            services.AddSingleton<LocationResolver>();
            services.AddSingleton<NationalLocationList>();
            services.AddSingleton<AlertFeed>();

            services.AddSingleton<IRecordSource, LFRecordSource>();
            services.AddSingleton<IRecordSource, CurrentObservationsSource>();
            services.AddSingleton<IRecordSource, DailyForecastSource>();
            services.AddSingleton<IRecordSource, HourlyForecastSource>();
            services.AddSingleton<IRecordSource, AirQualitySource>();
            services.AddIndexSource<AchesAndPainsResponse, AchesAndPains>(IndexEndpoints.AchesAndPains,
                (record, response) => record.Index = response.Index);
            services.AddIndexSource<BreathingResponse, Breathing>(IndexEndpoints.Breathing,
                (record, response) => record.Index = response.Index);
            services.AddIndexSource<DrySkinResponse, DrySkin>(IndexEndpoints.DrySkin,
                (record, response) => record.Index = response.Index);
            services.AddIndexSource<HeatingAndCoolingResponse, HeatingAndCooling>(IndexEndpoints.HeatingAndCooling,
                (record, response) => record.Index = response.Index);
            services.AddIndexSource<MosquitoActivityResponse, MosquitoActivity>(IndexEndpoints.MosquitoActivity,
                (record, response) => record.Index = response.Index);
            services.AddIndexSource<PollenForecastResponse, PollenForecast>(IndexEndpoints.PollenForecast,
                (record, response) => record.Index = response.Index, location => location.PllnId);
            services.AddIndexSource<WateringNeedsResponse, WateringNeeds>(IndexEndpoints.WateringNeeds,
                (record, response) => record.Index = response.Index);
            services.AddSingleton<IRecordSource, ClimatologySource>();
            services.AddSingleton<IRecordSource, HeadlineSource>();
            services.AddSingleton<IRecordSource, BulletinCrawlsSource>();

            services.AddHostedService<RecordDeliveryService>();
        }

        private void AddIndexSource<TResponse, TRecord>
        (
            ApiEndpoint<TResponse> endpoint,
            Func<TRecord, TResponse, DaypartIndex?> copyIndex,
            Func<Location, string?>? clientKey = null
        ) where TResponse : IndexResponse where TRecord : IndexRecord, new() => services.AddSingleton<IRecordSource>(provider =>
            new IndexSource<TResponse, TRecord>(provider.GetRequiredService<WeatherCompanyClient>(), endpoint, copyIndex,
                clientKey ?? (location => location.CoopId)));
    }
}
