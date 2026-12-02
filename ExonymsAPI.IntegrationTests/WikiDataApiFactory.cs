using System;
using System.Linq;
using System.Net.Http;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Moq;

using NuciAPI.Middleware.ExceptionHandling;

using ExonymsAPI.Client.TransliterationAPI;
using ExonymsAPI.Client.WikiData;
using ExonymsAPI.Configuration;
using ExonymsAPI.Service.Gatherers;

namespace ExonymsAPI.IntegrationTests
{
    internal sealed class WikiDataApiFactory : WebApplicationFactory<Program>
    {
        private readonly QueuedCountingHttpMessageHandler wikiDataHandler;
        private readonly WikiDataSettings wikiDataSettings;

        public WikiDataApiFactory(QueuedCountingHttpMessageHandler wikiDataHandler, WikiDataSettings wikiDataSettings)
        {
            this.wikiDataHandler = wikiDataHandler;
            this.wikiDataSettings = wikiDataSettings;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Production");

            builder.ConfigureServices(services =>
            {
                ServiceDescriptor? startupDescriptor = services.FirstOrDefault(
                    descriptor => descriptor.ServiceType == typeof(IStartup) || descriptor.ImplementationType == typeof(Startup));
                if (startupDescriptor is not null)
                {
                    services.Remove(startupDescriptor);
                }

                services
                    .AddControllers()
                    .AddApplicationPart(typeof(ExonymsAPI.API.Controllers.ExonymsController).Assembly);
                services.AddAuthorization();
                services.AddSingleton(new SecuritySettings { HmacSigningKey = "TestSigningKey123456789012345678901234" });
                services.AddSingleton(new TransliterationSettings { TransliterationApiBaseUrl = "http://localhost" });
                services.AddSingleton(wikiDataSettings);
                services.AddSingleton(new NuciLog.Configuration.NuciLoggerSettings());

                services.AddCustomServices();

                RemoveAll(services, typeof(IWikiDataClient));
                RemoveAll(services, typeof(IWikiDataGatherer));
                RemoveAll(services, typeof(ITransliterationApiClient));

                services.AddSingleton<IWikiDataClient>(_ => new WikiDataClient(wikiDataSettings, new HttpClient(wikiDataHandler)));
                services.AddSingleton<IWikiDataGatherer, WikiDataGatherer>();

                Mock<ITransliterationApiClient> transliterationClient = new();
                transliterationClient
                    .Setup(x => x.Transliterate(It.IsAny<string>(), It.IsAny<string>()))
                    .ReturnsAsync((string _, string name) => name);
                services.AddTransient(_ => transliterationClient.Object);
            });

            builder.Configure(app =>
            {
                app.UseNuciApiExceptionHandling();
                app.UseRouting();
                app.UseAuthorization();

                app.UseEndpoints(endpoints =>
                {
                    endpoints.MapControllers();
                });
            });

            base.ConfigureWebHost(builder);
        }

        private static void RemoveAll(IServiceCollection services, Type serviceType)
        {
            ServiceDescriptor[] descriptors = services.Where(x => x.ServiceType == serviceType).ToArray();

            foreach (ServiceDescriptor descriptor in descriptors)
            {
                services.Remove(descriptor);
            }
        }
    }
}
