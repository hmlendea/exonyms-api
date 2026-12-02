using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using NuciWeb.HTTP;

using ExonymsAPI.Configuration;

namespace ExonymsAPI.Client.WikiData
{
    public sealed class WikiDataClient(WikiDataSettings wikiDataSettings) : IWikiDataClient
    {
        private readonly HttpClient httpClient = HttpClientCreator.Create();
        private readonly SemaphoreSlim throttleGate = new(1, 1);

        private DateTime lastRequestTime = DateTime.MinValue;

        public async Task<HttpResponseMessage> SendAsync(string requestUri)
        {
            await throttleGate.WaitAsync();

            try
            {
                await ApplyThrottleDelay();

                lastRequestTime = DateTime.UtcNow;

                return await httpClient.GetAsync(requestUri);
            }
            finally
            {
                throttleGate.Release();
            }
        }

        private async Task ApplyThrottleDelay()
        {
            if (wikiDataSettings.RequestsPerSecond <= 0)
            {
                return;
            }

            TimeSpan minimumInterval = TimeSpan.FromSeconds(1d / wikiDataSettings.RequestsPerSecond);
            TimeSpan sinceLastRequest = DateTime.UtcNow - lastRequestTime;

            if (sinceLastRequest >= minimumInterval)
            {
                return;
            }

            await Task.Delay(minimumInterval - sinceLastRequest);
        }
    }
}
