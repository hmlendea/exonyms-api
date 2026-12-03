using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

using NuciWeb.HTTP;

using ExonymsAPI.Configuration;

namespace ExonymsAPI.Client.WikiData
{
    public sealed class WikiDataClient(WikiDataSettings wikiDataSettings, HttpClient httpClient, IWikiDataEntityCacheStore cacheStore) : IWikiDataClient
    {
        // The `www.` part is important to avoid being redirected to it, and possibly triggering a rate limit.
        private static string EntityEndpointFormat => "https://www.wikidata.org/wiki/Special:EntityData/{0}.json";

        private readonly SemaphoreSlim throttleGate = new(1, 1);
        private readonly ConcurrentDictionary<string, Lazy<Task<string>>> inFlightFetches = new();

        private DateTime lastRequestTime = DateTime.MinValue;

        public WikiDataClient(WikiDataSettings wikiDataSettings, HttpClient httpClient)
            : this(wikiDataSettings, httpClient, new InMemoryWikiDataEntityCacheStore())
        {
        }

        public WikiDataClient(WikiDataSettings wikiDataSettings)
            : this(wikiDataSettings, HttpClientCreator.Create())
        {
        }

        public async Task<string> GetEntityJsonAsync(string wikiDataId)
        {
            cacheStore.TryGetEntity(wikiDataId, out WikiDataEntityCacheEntry? cachedEntry);

            if (cachedEntry is not null && IsFresh(cachedEntry))
            {
                return cachedEntry.Json;
            }

            if (IsRateLimited(wikiDataId))
            {
                if (cachedEntry is not null)
                {
                    return cachedEntry.Json;
                }

                throw new HttpRequestException(
                    $"WikiData is rate-limiting the requests for '{wikiDataId}'.",
                    null,
                    HttpStatusCode.TooManyRequests);
            }

            Lazy<Task<string>> inFlightFetch = inFlightFetches.GetOrAdd(
                wikiDataId,
                _ => new Lazy<Task<string>>(
                    () => FetchEntityAsync(wikiDataId, cachedEntry),
                    LazyThreadSafetyMode.ExecutionAndPublication));

            try
            {
                return await inFlightFetch.Value;
            }
            finally
            {
                inFlightFetches.TryRemove(new KeyValuePair<string, Lazy<Task<string>>>(wikiDataId, inFlightFetch));
            }
        }

        private bool IsFresh(WikiDataEntityCacheEntry? cachedEntry)
        {
            if (cachedEntry is null)
            {
                return false;
            }

            if (wikiDataSettings.CacheDurationSeconds <= 0)
            {
                return false;
            }

            TimeSpan age = DateTime.UtcNow - cachedEntry.StoredAt;

            return age < TimeSpan.FromSeconds(wikiDataSettings.CacheDurationSeconds);
        }

        private bool IsRateLimited(string wikiDataId)
        {
            if (wikiDataSettings.NegativeCacheDurationSeconds <= 0)
            {
                return false;
            }

            if (!cacheStore.TryGetRateLimit(wikiDataId, out DateTime suppressedUntil))
            {
                return false;
            }

            if (DateTime.UtcNow < suppressedUntil)
            {
                return true;
            }

            cacheStore.RemoveRateLimit(wikiDataId);

            return false;
        }

        private void RecordRateLimit(string wikiDataId)
        {
            if (wikiDataSettings.NegativeCacheDurationSeconds <= 0)
            {
                return;
            }

            DateTime suppressedUntil = DateTime.UtcNow.AddSeconds(wikiDataSettings.NegativeCacheDurationSeconds);
            cacheStore.StoreRateLimit(wikiDataId, suppressedUntil);
        }

        private async Task<string> FetchEntityAsync(string wikiDataId, WikiDataEntityCacheEntry? cachedEntry)
        {
            string requestUri = string.Format(EntityEndpointFormat, wikiDataId);
            int maxRetries = wikiDataSettings.MaxRetries;
            int attempt = 0;
            HttpResponseMessage response;

            for (;;)
            {
                attempt++;
                response = await SendAsync(requestUri, cachedEntry?.EntityTag);

                if (response.StatusCode == HttpStatusCode.TooManyRequests && attempt <= maxRetries)
                {
                    await Task.Delay(GetRetryDelay(response, attempt));
                    continue;
                }

                break;
            }

            if (response.StatusCode == HttpStatusCode.NotModified && cachedEntry is not null)
            {
                string entityTag = cachedEntry.EntityTag;

                if (response.Headers.ETag is EntityTagHeaderValue responseEntityTag)
                {
                    entityTag = responseEntityTag.Tag;
                }

                StoreEntity(wikiDataId, cachedEntry.Json, entityTag);

                return cachedEntry.Json;
            }

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                if (cachedEntry is not null)
                {
                    return cachedEntry.Json;
                }

                RecordRateLimit(wikiDataId);

                throw new HttpRequestException(
                    $"WikiData rate-limited the request for '{wikiDataId}' after {maxRetries} retries.",
                    null,
                    HttpStatusCode.TooManyRequests);
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Failed to retrieve the WikiData entry for '{wikiDataId}': {response.StatusCode}",
                    null,
                    response.StatusCode);
            }

            string json = await response.Content.ReadAsStringAsync();
            StoreEntity(wikiDataId, json, response.Headers.ETag?.Tag ?? string.Empty);

            return json;
        }

        private void StoreEntity(string wikiDataId, string json, string entityTag)
        {
            WikiDataEntityCacheEntry cacheEntry = new()
            {
                Json = json,
                EntityTag = entityTag,
                StoredAt = DateTime.UtcNow
            };

            cacheStore.StoreEntity(wikiDataId, cacheEntry);
            cacheStore.RemoveRateLimit(wikiDataId);
        }

        private async Task<HttpResponseMessage> SendAsync(string requestUri, string? entityTag)
        {
            await throttleGate.WaitAsync();

            try
            {
                await ApplyThrottleDelay();

                lastRequestTime = DateTime.UtcNow;

                // `HttpClientCreator` only applies its HTTP/2 default to the shortcut methods
                // (`GetAsync` and the like). A manually constructed request starts at HTTP/1.1,
                // and its default `RequestVersionOrLower` policy refuses to upgrade it, while
                // WikiData rate-limits HTTP/1.1 entity requests.
                using HttpRequestMessage request = new(HttpMethod.Get, requestUri)
                {
                    Version = HttpClientCreator.DefaultHttpVersion,
                    VersionPolicy = HttpVersionPolicy.RequestVersionOrHigher
                };

                if (!string.IsNullOrWhiteSpace(entityTag))
                {
                    request.Headers.IfNoneMatch.Add(new EntityTagHeaderValue(entityTag));
                }

                return await httpClient.SendAsync(request);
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

        private TimeSpan GetRetryDelay(HttpResponseMessage response, int attempt)
        {
            TimeSpan delay = GetRequestedRetryDelay(response);

            if (delay <= TimeSpan.Zero)
            {
                delay = GetBackoffDelay(attempt);
            }

            TimeSpan maximumDelay = TimeSpan.FromSeconds(wikiDataSettings.MaxRetryDelaySeconds);
            bool isCapEnabled = wikiDataSettings.MaxRetryDelaySeconds > 0;
            bool isDelayExcessive = delay > maximumDelay;

            if (isCapEnabled && isDelayExcessive)
            {
                return maximumDelay;
            }

            return delay;
        }

        private static TimeSpan GetRequestedRetryDelay(HttpResponseMessage response)
        {
            TimeSpan? retryAfter = response.Headers.RetryAfter?.Delta;

            if (retryAfter is null && response.Headers.RetryAfter?.Date is DateTimeOffset retryDate)
            {
                retryAfter = retryDate - DateTimeOffset.UtcNow;
            }

            if (retryAfter is TimeSpan requestedDelay)
            {
                return requestedDelay;
            }

            return TimeSpan.Zero;
        }

        private static TimeSpan GetBackoffDelay(int attempt)
        {
            double baseDelay = Math.Pow(2, attempt);
            double jitter = Random.Shared.NextDouble();

            return TimeSpan.FromSeconds(baseDelay + jitter);
        }
    }
}
