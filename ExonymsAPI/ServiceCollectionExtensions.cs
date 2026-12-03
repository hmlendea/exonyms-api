using System;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using NuciAPI.Client;
using NuciLog;
using NuciLog.Configuration;
using NuciLog.Core;

using ExonymsAPI.Client.TransliterationAPI;
using ExonymsAPI.Client.WikiData;
using ExonymsAPI.Configuration;
using ExonymsAPI.Service;
using ExonymsAPI.Service.Gatherers;
using ExonymsAPI.Service.Processors;

namespace ExonymsAPI
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddConfigurations(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            TransliterationSettings transliterationSettings = new();
            SecuritySettings securitySettings = new();
            WikiDataSettings wikiDataSettings = new();
            NuciLoggerSettings nuciLoggerSettings = new();

            configuration.Bind(nameof(TransliterationSettings), transliterationSettings);
            configuration.Bind(nameof(SecuritySettings), securitySettings);
            configuration.GetSection(WikiDataSettings.SectionName).Bind(wikiDataSettings);
            configuration.Bind(nameof(NuciLoggerSettings), nuciLoggerSettings);

            services.AddSingleton(transliterationSettings);
            services.AddSingleton(securitySettings);
            services.AddSingleton(wikiDataSettings);
            services.AddSingleton(nuciLoggerSettings);

            return services;
        }

        public static IServiceCollection AddCustomServices(this IServiceCollection services)
            => services
                .AddSingleton<IExonymsService, ExonymsService>()
                .AddSingleton<INameNormaliser, NameNormaliser>()
                .AddSingleton<INameConstructor, NameConstructor>()
                .AddSingleton<IGeoNamesGatherer, GeoNamesGatherer>()
                .AddSingleton<IWikiDataEntityCacheStore>(provider => CreateWikiDataCacheStore(provider.GetRequiredService<WikiDataSettings>()))
                .AddSingleton<IWikiDataGatherer, WikiDataGatherer>()
                .AddSingleton<IWikiDataClient, WikiDataClient>()
                .AddTransient<ITransliterationApiClient, TransliterationApiClient>()
                .AddTransient<INuciApiClient>(provider => new NuciApiClient(provider.GetRequiredService<TransliterationSettings>().TransliterationApiBaseUrl))
                .AddTransient<ILogger, NuciLogger>();

        private static IWikiDataEntityCacheStore CreateWikiDataCacheStore(WikiDataSettings wikiDataSettings)
        {
            if (string.IsNullOrWhiteSpace(wikiDataSettings.CacheDirectory))
            {
                return new InMemoryWikiDataEntityCacheStore();
            }

            return new FileWikiDataEntityCacheStore(wikiDataSettings.CacheDirectory);
        }
    }
}
