using System;

namespace ExonymsAPI.Client.WikiData
{
    /// <summary>
    /// Stores WikiData entity documents and temporary rate-limit state.
    /// </summary>
    public interface IWikiDataEntityCacheStore
    {
        /// <summary>
        /// Gets a cached entity document.
        /// </summary>
        bool TryGetEntity(string wikiDataId, out WikiDataEntityCacheEntry? cacheEntry);

        /// <summary>
        /// Stores an entity document.
        /// </summary>
        void StoreEntity(string wikiDataId, WikiDataEntityCacheEntry cacheEntry);

        /// <summary>
        /// Gets the temporary rate-limit expiry for an entity.
        /// </summary>
        bool TryGetRateLimit(string wikiDataId, out DateTime suppressedUntil);

        /// <summary>
        /// Stores a temporary rate-limit expiry for an entity.
        /// </summary>
        void StoreRateLimit(string wikiDataId, DateTime suppressedUntil);

        /// <summary>
        /// Removes temporary rate-limit state for an entity.
        /// </summary>
        void RemoveRateLimit(string wikiDataId);
    }
}
