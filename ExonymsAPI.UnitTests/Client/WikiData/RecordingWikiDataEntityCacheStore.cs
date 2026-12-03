using System;
using System.Collections.Concurrent;

using ExonymsAPI.Client.WikiData;

namespace ExonymsAPI.UnitTests.Client.WikiData
{
    internal sealed class RecordingWikiDataEntityCacheStore : IWikiDataEntityCacheStore
    {
        private readonly ConcurrentDictionary<string, WikiDataEntityCacheEntry> entities = new();
        private readonly ConcurrentDictionary<string, DateTime> rateLimitedUntil = new();

        public bool TryGetEntity(string wikiDataId, out WikiDataEntityCacheEntry cacheEntry)
            => entities.TryGetValue(wikiDataId, out cacheEntry);

        public void StoreEntity(string wikiDataId, WikiDataEntityCacheEntry cacheEntry)
            => entities[wikiDataId] = cacheEntry;

        public bool TryGetRateLimit(string wikiDataId, out DateTime suppressedUntil)
            => rateLimitedUntil.TryGetValue(wikiDataId, out suppressedUntil);

        public void StoreRateLimit(string wikiDataId, DateTime suppressedUntil)
            => rateLimitedUntil[wikiDataId] = suppressedUntil;

        public void RemoveRateLimit(string wikiDataId)
            => rateLimitedUntil.TryRemove(wikiDataId, out _);
    }
}
