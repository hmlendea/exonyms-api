using System;
using System.IO;
using System.Threading.Tasks;

using NUnit.Framework;

using ExonymsAPI.Client.WikiData;
using ExonymsAPI.Configuration;

namespace ExonymsAPI.UnitTests.Client.WikiData
{
    public sealed class FileWikiDataEntityCacheStoreTests
    {
        private const string EntityIdentifier = "Q123";
        private const string OtherEntityIdentifier = "Q42";
        private const string EntityJson = "{\"entities\":{\"Q123\":{\"labels\":{},\"sitelinks\":{}}}}";
        private const string EntityTag = "\"etag-1\"";

        private string cacheDirectory;

        [SetUp]
        public void SetUp()
        {
            cacheDirectory = Path.Combine(Path.GetTempPath(), $"exonyms-wikidata-cache-{Guid.NewGuid():N}");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(cacheDirectory))
            {
                Directory.Delete(cacheDirectory, recursive: true);
            }
        }

        [Test]
        public void GivenAStoredEntity_WhenReadFromANewStoreInstance_ThenTheEntitySurvivesTheRestart()
        {
            CreateStore().StoreEntity(EntityIdentifier, BuildEntry());

            bool wasFound = CreateStore().TryGetEntity(EntityIdentifier, out WikiDataEntityCacheEntry? cacheEntry);

            Assert.That(wasFound, Is.True);
            Assert.That(cacheEntry!.Json, Is.EqualTo(EntityJson));
            Assert.That(cacheEntry.EntityTag, Is.EqualTo(EntityTag));
        }

        [Test]
        public void GivenAStoredEntity_WhenReadFromANewStoreInstance_ThenTheStoredTimestampIsPreserved()
        {
            DateTime storedAt = new(2026, 8, 5, 12, 30, 0, DateTimeKind.Utc);

            CreateStore().StoreEntity(EntityIdentifier, BuildEntry(storedAt));

            CreateStore().TryGetEntity(EntityIdentifier, out WikiDataEntityCacheEntry? cacheEntry);

            Assert.That(cacheEntry!.StoredAt.ToUniversalTime(), Is.EqualTo(storedAt));
        }

        [Test]
        public void GivenNoStoredEntity_WhenReading_ThenNothingIsReturned()
        {
            bool wasFound = CreateStore().TryGetEntity(EntityIdentifier, out WikiDataEntityCacheEntry? cacheEntry);

            Assert.That(wasFound, Is.False);
            Assert.That(cacheEntry, Is.Null);
        }

        [Test]
        public void GivenADifferentStoredEntity_WhenReadingAnIdentifier_ThenOnlyThatIdentifierIsReturned()
        {
            IWikiDataEntityCacheStore store = CreateStore();
            store.StoreEntity(OtherEntityIdentifier, BuildEntry());

            bool wasIdentifierFound = store.TryGetEntity(EntityIdentifier, out WikiDataEntityCacheEntry? cacheEntry);
            bool wasOtherIdentifierFound = store.TryGetEntity(OtherEntityIdentifier, out WikiDataEntityCacheEntry? otherCacheEntry);

            Assert.That(wasIdentifierFound, Is.False);
            Assert.That(cacheEntry, Is.Null);
            Assert.That(wasOtherIdentifierFound, Is.True);
            Assert.That(otherCacheEntry!.Json, Is.EqualTo(EntityJson));
        }

        [Test]
        public void GivenACorruptCacheFile_WhenReading_ThenNothingIsReturnedInsteadOfThrowing()
        {
            WriteCacheFile(EntityIdentifier, "{\"json\": [}");

            bool wasFound = CreateStore().TryGetEntity(EntityIdentifier, out WikiDataEntityCacheEntry? cacheEntry);

            Assert.That(wasFound, Is.False);
            Assert.That(cacheEntry, Is.Null);
        }

        [Test]
        public void GivenACorruptCacheFile_WhenStoringAnEntity_ThenTheCorruptFileIsReplaced()
        {
            WriteCacheFile(EntityIdentifier, "not json");

            CreateStore().StoreEntity(EntityIdentifier, BuildEntry());

            bool wasFound = CreateStore().TryGetEntity(EntityIdentifier, out WikiDataEntityCacheEntry? cacheEntry);

            Assert.That(wasFound, Is.True);
            Assert.That(cacheEntry!.Json, Is.EqualTo(EntityJson));
        }

        [Test]
        public void GivenAMissingCacheDirectory_WhenStoringAnEntity_ThenTheDirectoryAndFileAreCreated()
        {
            CreateStore().StoreEntity(EntityIdentifier, BuildEntry());

            Assert.That(Directory.Exists(cacheDirectory), Is.True);
            Assert.That(File.Exists(Path.Combine(cacheDirectory, $"{EntityIdentifier}.json")), Is.True);
        }

        [Test]
        public void GivenAStoredEntity_WhenStoringAgain_ThenNoTemporaryFileRemains()
        {
            IWikiDataEntityCacheStore store = CreateStore();
            store.StoreEntity(EntityIdentifier, BuildEntry());
            store.StoreEntity(EntityIdentifier, BuildEntry());

            string[] files = Directory.GetFiles(cacheDirectory);

            Assert.That(files, Has.Length.EqualTo(1));
            Assert.That(Path.GetExtension(files[0]), Is.EqualTo(".json"));
        }

        [Test]
        public void GivenAStoredRateLimit_WhenReadFromANewStoreInstance_ThenTheRateLimitSurvivesTheRestart()
        {
            DateTime suppressedUntil = new(2026, 8, 5, 12, 30, 0, DateTimeKind.Utc);

            CreateStore().StoreRateLimit(EntityIdentifier, suppressedUntil);

            bool wasFound = CreateStore().TryGetRateLimit(EntityIdentifier, out DateTime restoredSuppression);

            Assert.That(wasFound, Is.True);
            Assert.That(restoredSuppression.ToUniversalTime(), Is.EqualTo(suppressedUntil));
        }

        [Test]
        public void GivenNoStoredRateLimit_WhenReading_ThenNothingIsReturned()
        {
            bool wasFound = CreateStore().TryGetRateLimit(EntityIdentifier, out DateTime suppressedUntil);

            Assert.That(wasFound, Is.False);
            Assert.That(suppressedUntil, Is.EqualTo(default(DateTime)));
        }

        [Test]
        public void GivenAStoredRateLimit_WhenRemovingIt_ThenTheRemovalSurvivesANewStoreInstance()
        {
            IWikiDataEntityCacheStore store = CreateStore();
            store.StoreRateLimit(EntityIdentifier, DateTime.UtcNow.AddMinutes(1));

            store.RemoveRateLimit(EntityIdentifier);

            Assert.That(CreateStore().TryGetRateLimit(EntityIdentifier, out _), Is.False);
        }

        [Test]
        public void GivenAStoredRateLimit_WhenStoringAnEntity_ThenTheRateLimitIsCleared()
        {
            IWikiDataEntityCacheStore store = CreateStore();
            store.StoreRateLimit(EntityIdentifier, DateTime.UtcNow.AddMinutes(1));

            store.StoreEntity(EntityIdentifier, BuildEntry());

            Assert.That(store.TryGetRateLimit(EntityIdentifier, out _), Is.False);
        }

        [Test]
        public void GivenAStoredEntity_WhenStoringARateLimit_ThenTheEntityIsRetained()
        {
            IWikiDataEntityCacheStore store = CreateStore();
            store.StoreEntity(EntityIdentifier, BuildEntry());

            store.StoreRateLimit(EntityIdentifier, DateTime.UtcNow.AddMinutes(1));

            bool wasFound = CreateStore().TryGetEntity(EntityIdentifier, out WikiDataEntityCacheEntry? cacheEntry);

            Assert.That(wasFound, Is.True);
            Assert.That(cacheEntry!.Json, Is.EqualTo(EntityJson));
        }

        [Test]
        public void GivenAnEmptyEntityDocument_WhenReading_ThenNothingIsReturned()
        {
            IWikiDataEntityCacheStore store = CreateStore();
            store.StoreEntity(EntityIdentifier, new WikiDataEntityCacheEntry());

            bool wasFound = store.TryGetEntity(EntityIdentifier, out WikiDataEntityCacheEntry? cacheEntry);

            Assert.That(wasFound, Is.False);
            Assert.That(cacheEntry, Is.Null);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void GivenAMissingCacheDirectory_WhenConstructing_ThenAnExceptionIsThrown(string? configuredDirectory)
            => Assert.Catch<ArgumentException>(() => new FileWikiDataEntityCacheStore(configuredDirectory));

        [Test]
        public void GivenWikiDataSettingsWithACacheDirectory_WhenConstructing_ThenTheDirectoryIsUsed()
        {
            WikiDataSettings wikiDataSettings = new() { CacheDirectory = cacheDirectory };

            IWikiDataEntityCacheStore store = new FileWikiDataEntityCacheStore(wikiDataSettings);
            store.StoreEntity(EntityIdentifier, BuildEntry());

            Assert.That(File.Exists(Path.Combine(cacheDirectory, $"{EntityIdentifier}.json")), Is.True);
        }

        [Test]
        public async Task GivenConcurrentStoresOfTheSameEntity_WhenReading_ThenTheStoredEntryIsNotCorrupted()
        {
            IWikiDataEntityCacheStore store = CreateStore();

            Task[] writes = new Task[8];
            for (int i = 0; i < writes.Length; i++)
            {
                writes[i] = Task.Run(() => store.StoreEntity(EntityIdentifier, BuildEntry()));
            }

            await Task.WhenAll(writes);

            bool wasFound = CreateStore().TryGetEntity(EntityIdentifier, out WikiDataEntityCacheEntry? cacheEntry);

            Assert.That(wasFound, Is.True);
            Assert.That(cacheEntry!.Json, Is.EqualTo(EntityJson));
        }

        [TestCase("Q123")]
        [TestCase("Q42")]
        [TestCase("Q310350")]
        public void GivenAnIdentifier_WhenStoring_ThenTheFileIsNamedAfterTheIdentifier(string wikiDataId)
        {
            CreateStore().StoreEntity(wikiDataId, BuildEntry());

            Assert.That(File.Exists(Path.Combine(cacheDirectory, $"{wikiDataId}.json")), Is.True);
        }

        [Test]
        public void GivenAnIdentifierWithInvalidFileNameCharacters_WhenStoring_ThenNoExceptionIsThrown()
        {
            IWikiDataEntityCacheStore store = CreateStore();

            store.StoreEntity("Q1/2", BuildEntry());

            Assert.That(Directory.GetFiles(cacheDirectory), Is.Not.Empty);
        }

        private IWikiDataEntityCacheStore CreateStore()
            => new FileWikiDataEntityCacheStore(cacheDirectory);

        private void WriteCacheFile(string wikiDataId, string content)
        {
            Directory.CreateDirectory(cacheDirectory);
            File.WriteAllText(Path.Combine(cacheDirectory, $"{wikiDataId}.json"), content);
        }

        private static WikiDataEntityCacheEntry BuildEntry()
            => BuildEntry(DateTime.UtcNow);

        private static WikiDataEntityCacheEntry BuildEntry(DateTime storedAt)
            => new()
            {
                Json = EntityJson,
                EntityTag = EntityTag,
                StoredAt = storedAt
            };
    }
}