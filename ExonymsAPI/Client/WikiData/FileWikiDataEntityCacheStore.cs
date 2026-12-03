using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Text.Json;

using ExonymsAPI.Configuration;

namespace ExonymsAPI.Client.WikiData
{
    /// <summary>
    /// Persists WikiData entity documents and rate-limit state as one JSON file per identifier,
    /// so the cache survives a process restart. Entries are read lazily and each file is replaced
    /// atomically.
    /// </summary>
    public sealed class FileWikiDataEntityCacheStore : IWikiDataEntityCacheStore
    {
        private const string FileExtension = ".json";
        private const string TemporaryFileExtension = ".tmp";
        private const string TimestampFormat = "O";

        private static readonly JsonSerializerOptions SerializerOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly ConcurrentDictionary<string, WikiDataFileCacheDocument> documents = new();
        private readonly ConcurrentDictionary<string, object> fileLocks = new();
        private readonly string cacheDirectory;

        /// <summary>
        /// Creates a file-backed cache store using the configured cache directory.
        /// </summary>
        /// <param name="wikiDataSettings">The WikiData settings that hold the cache directory.</param>
        public FileWikiDataEntityCacheStore(WikiDataSettings wikiDataSettings)
            : this(wikiDataSettings.CacheDirectory)
        {
        }

        /// <summary>
        /// Creates a file-backed cache store using the specified directory.
        /// </summary>
        /// <param name="cacheDirectory">The directory that holds the cache files.</param>
        public FileWikiDataEntityCacheStore(string? cacheDirectory)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(cacheDirectory);

            this.cacheDirectory = cacheDirectory;
        }

        bool IWikiDataEntityCacheStore.TryGetEntity(string wikiDataId, out WikiDataEntityCacheEntry? cacheEntry)
        {
            WikiDataFileCacheDocument? document = GetDocument(wikiDataId);

            if (document is null || string.IsNullOrWhiteSpace(document.Json))
            {
                cacheEntry = null;

                return false;
            }

            cacheEntry = new WikiDataEntityCacheEntry
            {
                Json = document.Json,
                EntityTag = document.EntityTag ?? string.Empty,
                StoredAt = ParseTimestamp(document.StoredAt)
            };

            return true;
        }

        void IWikiDataEntityCacheStore.StoreEntity(string wikiDataId, WikiDataEntityCacheEntry cacheEntry)
        {
            ArgumentNullException.ThrowIfNull(cacheEntry);

            lock (GetFileLock(wikiDataId))
            {
                WikiDataFileCacheDocument document = GetOrCreateDocument(wikiDataId);

                document.Json = cacheEntry.Json;
                document.EntityTag = cacheEntry.EntityTag;
                document.StoredAt = cacheEntry.StoredAt.ToString(TimestampFormat, CultureInfo.InvariantCulture);
                document.RateLimitedUntil = null;

                WriteDocument(wikiDataId, document);
            }
        }

        bool IWikiDataEntityCacheStore.TryGetRateLimit(string wikiDataId, out DateTime suppressedUntil)
        {
            WikiDataFileCacheDocument? document = GetDocument(wikiDataId);

            if (document is null || string.IsNullOrWhiteSpace(document.RateLimitedUntil))
            {
                suppressedUntil = default;

                return false;
            }

            if (!DateTime.TryParse(
                document.RateLimitedUntil,
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out suppressedUntil))
            {
                suppressedUntil = default;

                return false;
            }

            return true;
        }

        void IWikiDataEntityCacheStore.StoreRateLimit(string wikiDataId, DateTime suppressedUntil)
        {
            lock (GetFileLock(wikiDataId))
            {
                WikiDataFileCacheDocument document = GetOrCreateDocument(wikiDataId);

                document.RateLimitedUntil = suppressedUntil.ToString(TimestampFormat, CultureInfo.InvariantCulture);

                WriteDocument(wikiDataId, document);
            }
        }

        void IWikiDataEntityCacheStore.RemoveRateLimit(string wikiDataId)
        {
            lock (GetFileLock(wikiDataId))
            {
                WikiDataFileCacheDocument? document = GetDocument(wikiDataId);

                if (document is null || document.RateLimitedUntil is null)
                {
                    return;
                }

                document.RateLimitedUntil = null;

                WriteDocument(wikiDataId, document);
            }
        }

        private static DateTime ParseTimestamp(string timestamp)
        {
            if (string.IsNullOrWhiteSpace(timestamp))
            {
                return default;
            }

            if (!DateTime.TryParse(
                timestamp,
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out DateTime parsedTimestamp))
            {
                return default;
            }

            return parsedTimestamp;
        }

        private WikiDataFileCacheDocument GetOrCreateDocument(string wikiDataId)
        {
            WikiDataFileCacheDocument? document = GetDocument(wikiDataId);

            if (document is null)
            {
                document = new WikiDataFileCacheDocument();
            }

            return document;
        }

        private WikiDataFileCacheDocument? GetDocument(string wikiDataId)
        {
            if (documents.TryGetValue(wikiDataId, out WikiDataFileCacheDocument? cachedDocument))
            {
                return cachedDocument;
            }

            WikiDataFileCacheDocument? document = ReadDocument(wikiDataId);

            if (document is null)
            {
                return null;
            }

            documents[wikiDataId] = document;

            return document;
        }

        private WikiDataFileCacheDocument? ReadDocument(string wikiDataId)
        {
            string filePath = GetFilePath(wikiDataId);

            if (!File.Exists(filePath))
            {
                return null;
            }

            try
            {
                string content = File.ReadAllText(filePath);

                return JsonSerializer.Deserialize<WikiDataFileCacheDocument>(content, SerializerOptions);
            }
            catch (JsonException)
            {
                return null;
            }
            catch (IOException)
            {
                return null;
            }
        }

        private void WriteDocument(string wikiDataId, WikiDataFileCacheDocument document)
        {
            Directory.CreateDirectory(cacheDirectory);

            string filePath = GetFilePath(wikiDataId);
            string temporaryFilePath = filePath + TemporaryFileExtension;

            string content = JsonSerializer.Serialize(document, SerializerOptions);

            File.WriteAllText(temporaryFilePath, content);
            File.Move(temporaryFilePath, filePath, overwrite: true);

            documents[wikiDataId] = document;
        }

        private string GetFilePath(string wikiDataId)
            => Path.Combine(cacheDirectory, GetFileName(wikiDataId) + FileExtension);

        private static string GetFileName(string wikiDataId)
        {
            if (string.IsNullOrWhiteSpace(wikiDataId))
            {
                return "invalid";
            }

            if (wikiDataId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                return "invalid";
            }

            return wikiDataId;
        }

        private object GetFileLock(string wikiDataId)
            => fileLocks.GetOrAdd(wikiDataId, _ => new object());
    }
}