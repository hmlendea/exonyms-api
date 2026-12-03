using System;
using System.Collections.Concurrent;

namespace ExonymsAPI.Client.WikiData
{
    internal sealed class InMemoryWikiDataEntityCacheStore : IWikiDataEntityCacheStore
    {
        private readonly ConcurrentDictionary<string, WikiDataEntityCacheEntry> entityCache = new();
        private readonly ConcurrentDictionary<string, DateTime> rateLimitedUntil = new();

        bool IWikiDataEntityCacheStore.TryGetEntity(string wikiDataId, out WikiDataEntityCacheEntry? cacheEntry)
            => entityCache.TryGetValue(wikiDataId, out cacheEntry);

        void IWikiDataEntityCacheStore.StoreEntity(string wikiDataId, WikiDataEntityCacheEntry cacheEntry)
            => entityCache[wikiDataId] = cacheEntry;

        bool IWikiDataEntityCacheStore.TryGetRateLimit(string wikiDataId, out DateTime suppressedUntil)
            => rateLimitedUntil.TryGetValue(wikiDataId, out suppressedUntil);

        void IWikiDataEntityCacheStore.StoreRateLimit(string wikiDataId, DateTime suppressedUntil)
            => rateLimitedUntil[wikiDataId] = suppressedUntil;

        void IWikiDataEntityCacheStore.RemoveRateLimit(string wikiDataId)
            => rateLimitedUntil.TryRemove(wikiDataId, out _);
    }
}
