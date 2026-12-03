using System;
using System.IO;

using NuciDAL.Repositories;

using ExonymsAPI.Configuration;

namespace ExonymsAPI.Client.WikiData
{
    /// <summary>
    /// Persists WikiData entity documents and rate-limit state through a NuciDAL JSON repository,
    /// so the cache survives a process restart. The repository loads lazily and writes atomically
    /// when changes are saved.
    /// </summary>
    public sealed class FileWikiDataEntityCacheStore : IWikiDataEntityCacheStore
    {
        private const string TemporaryFileExtension = ".tmp";

        private readonly IFileRepository<WikiDataCacheEntity> repository;

        /// <summary>
        /// Creates a file-backed cache store using the configured cache file.
        /// </summary>
        /// <param name="wikiDataSettings">The WikiData settings that hold the cache file path.</param>
        public FileWikiDataEntityCacheStore(WikiDataSettings wikiDataSettings)
            : this(wikiDataSettings?.CacheFilePath)
        {
        }

        /// <summary>
        /// Creates a file-backed cache store using the specified cache file path.
        /// </summary>
        /// <param name="cacheFilePath">The path of the cache file.</param>
        public FileWikiDataEntityCacheStore(string? cacheFilePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(cacheFilePath);

            string? directory = Path.GetDirectoryName(Path.GetFullPath(cacheFilePath));

            if (directory is not null)
            {
                Directory.CreateDirectory(directory);
            }

            EnsureStoreFileExists(cacheFilePath);

            repository = new JsonRepository<WikiDataCacheEntity>(cacheFilePath);
        }

        private static void EnsureStoreFileExists(string cacheFilePath)
        {
            if (File.Exists(cacheFilePath))
            {
                return;
            }

            string temporaryFilePath = cacheFilePath + TemporaryFileExtension;
            string emptyCollection = "[" + "]";

            File.WriteAllText(temporaryFilePath, emptyCollection);

            try
            {
                File.Move(temporaryFilePath, cacheFilePath, overwrite: false);
            }
            catch (IOException) when (File.Exists(cacheFilePath))
            {
                File.Delete(temporaryFilePath);
            }
        }

        bool IWikiDataEntityCacheStore.TryGetEntity(string wikiDataId, out WikiDataEntityCacheEntry? cacheEntry)
        {
            WikiDataCacheEntity? entity = repository.TryGet(wikiDataId);

            if (entity is null || string.IsNullOrWhiteSpace(entity.Json))
            {
                cacheEntry = null;

                return false;
            }

            cacheEntry = new WikiDataEntityCacheEntry
            {
                Json = entity.Json,
                EntityTag = entity.EntityTag,
                StoredAt = entity.StoredAt
            };

            return true;
        }

        void IWikiDataEntityCacheStore.StoreEntity(string wikiDataId, WikiDataEntityCacheEntry cacheEntry)
        {
            ArgumentNullException.ThrowIfNull(cacheEntry);

            WikiDataCacheEntity entity = new()
            {
                Id = wikiDataId,
                Json = cacheEntry.Json,
                EntityTag = cacheEntry.EntityTag,
                StoredAt = cacheEntry.StoredAt,
                RateLimitedUntil = null
            };

            repository.Upsert(entity);
            repository.SaveChanges();
        }

        bool IWikiDataEntityCacheStore.TryGetRateLimit(string wikiDataId, out DateTime suppressedUntil)
        {
            WikiDataCacheEntity? entity = repository.TryGet(wikiDataId);

            if (entity?.RateLimitedUntil is not DateTime rateLimitedUntil)
            {
                suppressedUntil = default;

                return false;
            }

            suppressedUntil = rateLimitedUntil;

            return true;
        }

        void IWikiDataEntityCacheStore.StoreRateLimit(string wikiDataId, DateTime suppressedUntil)
        {
            WikiDataCacheEntity? entity = repository.TryGet(wikiDataId);

            if (entity is null)
            {
                entity = new WikiDataCacheEntity { Id = wikiDataId };
            }

            entity.RateLimitedUntil = suppressedUntil;

            repository.Upsert(entity);
            repository.SaveChanges();
        }

        void IWikiDataEntityCacheStore.RemoveRateLimit(string wikiDataId)
        {
            WikiDataCacheEntity? entity = repository.TryGet(wikiDataId);

            if (entity?.RateLimitedUntil is null)
            {
                return;
            }

            entity.RateLimitedUntil = null;

            repository.Upsert(entity);
            repository.SaveChanges();
        }
    }
}