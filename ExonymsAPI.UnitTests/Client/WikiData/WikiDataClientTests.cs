using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

using NUnit.Framework;

using ExonymsAPI.Client.WikiData;
using ExonymsAPI.Configuration;

namespace ExonymsAPI.UnitTests.Client.WikiData
{
    public sealed class WikiDataClientTests
    {
        private const string EntityJson = "{\"entities\":{\"Q123\":{\"labels\":{},\"sitelinks\":{}}}}";
        private const string UpdatedEntityJson = "{\"entities\":{\"Q123\":{\"labels\":{\"en\":{\"value\":\"Updated\"}},\"sitelinks\":{}}}}";
        private const string EntityTag = "\"etag-1\"";
        private const string UpdatedEntityTag = "\"etag-2\"";
        private const string EntityIdentifier = "Q123";
        private const string ExpectedRequestUri = "https://www.wikidata.org/wiki/Special:EntityData/Q123.json";

        [Test]
        public async Task GivenNoCachedEntity_WhenFetching_ThenTheEntityIsRequestedAndReturned()
        {
            SequencedHttpMessageHandler handler = new(BuildOkResponse(EntityJson, EntityTag));
            WikiDataClient client = BuildClient(handler);

            string json = await client.GetEntityJsonAsync(EntityIdentifier);

            Assert.That(json, Is.EqualTo(EntityJson));
            Assert.That(handler.InvocationCount, Is.EqualTo(1));
        }

        [Test]
        public async Task GivenNoCachedEntity_WhenFetching_ThenTheCanonicalEntityEndpointIsUsed()
        {
            SequencedHttpMessageHandler handler = new(BuildOkResponse(EntityJson, EntityTag));
            WikiDataClient client = BuildClient(handler);

            await client.GetEntityJsonAsync(EntityIdentifier);

            Assert.That(handler.RequestUris[0].ToString(), Is.EqualTo(ExpectedRequestUri));
        }

        [Test]
        public async Task GivenAnInjectedCacheStore_WhenFetching_ThenTheEntityIsStoredThroughTheStore()
        {
            SequencedHttpMessageHandler handler = new(BuildOkResponse(EntityJson, EntityTag));
            RecordingWikiDataEntityCacheStore cacheStore = new();
            WikiDataClient client = new(
                new WikiDataSettings { RequestsPerSecond = 0 },
                new HttpClient(handler),
                cacheStore);

            await client.GetEntityJsonAsync(EntityIdentifier);

            Assert.That(cacheStore.TryGetEntity(EntityIdentifier, out WikiDataEntityCacheEntry cacheEntry), Is.True);
            Assert.That(cacheEntry.Json, Is.EqualTo(EntityJson));
            Assert.That(cacheEntry.EntityTag, Is.EqualTo(EntityTag));
        }

        [Test]
        public async Task GivenAnInjectedCacheStore_WhenRateLimited_ThenTheRateLimitIsStoredThroughTheStore()
        {
            SequencedHttpMessageHandler handler = new(new HttpResponseMessage(HttpStatusCode.TooManyRequests));
            RecordingWikiDataEntityCacheStore cacheStore = new();
            WikiDataClient client = new(
                new WikiDataSettings
                {
                    MaxRetries = 0,
                    NegativeCacheDurationSeconds = 60,
                    RequestsPerSecond = 0
                },
                new HttpClient(handler),
                cacheStore);

            await Assert.ThrowsAsync<HttpRequestException>(
                async () => await client.GetEntityJsonAsync(EntityIdentifier));

            Assert.That(cacheStore.TryGetRateLimit(EntityIdentifier, out DateTime suppressedUntil), Is.True);
            Assert.That(suppressedUntil, Is.GreaterThan(DateTime.UtcNow));
        }

        [Test]
        public async Task GivenNoCachedEntity_WhenFetching_ThenNoConditionalHeaderIsSent()
        {
            SequencedHttpMessageHandler handler = new(BuildOkResponse(EntityJson, EntityTag));
            WikiDataClient client = BuildClient(handler);

            await client.GetEntityJsonAsync(EntityIdentifier);

            Assert.That(handler.ReceivedEntityTags[0], Is.Empty);
        }

        [Test]
        public async Task GivenAFreshCachedEntity_WhenFetching_ThenTheCachedJsonIsReturnedWithoutAnOriginRequest()
        {
            SequencedHttpMessageHandler handler = new(BuildOkResponse(EntityJson, EntityTag));
            WikiDataClient client = BuildClient(handler, cacheDurationSeconds: 3600);

            await client.GetEntityJsonAsync(EntityIdentifier);
            string firstJson = await client.GetEntityJsonAsync(EntityIdentifier);
            string secondJson = await client.GetEntityJsonAsync(EntityIdentifier);

            Assert.That(firstJson, Is.EqualTo(EntityJson));
            Assert.That(secondJson, Is.EqualTo(EntityJson));
            Assert.That(handler.InvocationCount, Is.EqualTo(1));
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(-86400)]
        public async Task GivenANonPositiveCacheDuration_WhenFetching_ThenEveryRequestReachesTheOrigin(int cacheDurationSeconds)
        {
            SequencedHttpMessageHandler handler = new(
                BuildOkResponse(EntityJson, EntityTag),
                BuildOkResponse(EntityJson, EntityTag));
            WikiDataClient client = BuildClient(handler, cacheDurationSeconds: cacheDurationSeconds);

            await client.GetEntityJsonAsync(EntityIdentifier);
            await client.GetEntityJsonAsync(EntityIdentifier);

            Assert.That(handler.InvocationCount, Is.EqualTo(2));
        }

        [Test]
        public async Task GivenAStaleCachedEntity_WhenRevalidating_ThenTheStoredEntityTagIsSent()
        {
            SequencedHttpMessageHandler handler = new(
                BuildOkResponse(EntityJson, EntityTag),
                new HttpResponseMessage(HttpStatusCode.NotModified));
            WikiDataClient client = BuildClient(handler, cacheDurationSeconds: 0);

            await client.GetEntityJsonAsync(EntityIdentifier);
            await client.GetEntityJsonAsync(EntityIdentifier);

            Assert.That(handler.ReceivedEntityTags[1], Is.EqualTo(EntityTag));
        }

        [Test]
        public async Task GivenAStaleCachedEntityAndANotModifiedResponse_WhenFetching_ThenTheCachedEntityIsReturned()
        {
            SequencedHttpMessageHandler handler = new(
                BuildOkResponse(EntityJson, EntityTag),
                new HttpResponseMessage(HttpStatusCode.NotModified));
            WikiDataClient client = BuildClient(handler, cacheDurationSeconds: 0);

            await client.GetEntityJsonAsync(EntityIdentifier);
            string json = await client.GetEntityJsonAsync(EntityIdentifier);

            Assert.That(json, Is.EqualTo(EntityJson));
        }

        [Test]
        public async Task GivenANotModifiedResponse_WhenRevalidating_ThenTheStoredEntityTagIsPreservedWhenTheResponseOmitsIt()
        {
            SequencedHttpMessageHandler handler = new(
                BuildOkResponse(EntityJson, EntityTag),
                new HttpResponseMessage(HttpStatusCode.NotModified),
                new HttpResponseMessage(HttpStatusCode.NotModified));
            WikiDataClient client = BuildClient(handler, cacheDurationSeconds: 0);

            await client.GetEntityJsonAsync(EntityIdentifier);
            await client.GetEntityJsonAsync(EntityIdentifier);
            await client.GetEntityJsonAsync(EntityIdentifier);

            Assert.That(handler.ReceivedEntityTags[2], Is.EqualTo(EntityTag));
        }

        [Test]
        public async Task GivenANotModifiedResponseWithoutEntityTag_WhenRevalidating_ThenTheCachedEntityIsStillReturned()
        {
            SequencedHttpMessageHandler handler = new(
                BuildOkResponse(EntityJson, EntityTag),
                new HttpResponseMessage(HttpStatusCode.NotModified));
            WikiDataClient client = BuildClient(handler, cacheDurationSeconds: 0);

            await client.GetEntityJsonAsync(EntityIdentifier);
            string json = await client.GetEntityJsonAsync(EntityIdentifier);

            Assert.That(json, Is.EqualTo(EntityJson));
        }

        [Test]
        public async Task GivenANotModifiedResponseWithoutACachedEntity_WhenFetching_ThenAnHttpRequestExceptionCarryingTheStatusIsThrown()
        {
            SequencedHttpMessageHandler handler = new(new HttpResponseMessage(HttpStatusCode.NotModified));
            WikiDataClient client = BuildClient(handler);

            HttpRequestException exception = (await Assert.ThrowsAsync<HttpRequestException>(
                async () => await client.GetEntityJsonAsync(EntityIdentifier)))!;

            Assert.That(exception.StatusCode, Is.EqualTo(HttpStatusCode.NotModified));
        }

        [Test]
        public async Task GivenAChangedEntity_WhenRevalidating_ThenTheUpdatedEntityIsReturned()
        {
            SequencedHttpMessageHandler handler = new(
                BuildOkResponse(EntityJson, EntityTag),
                BuildOkResponse(UpdatedEntityJson, UpdatedEntityTag));
            WikiDataClient client = BuildClient(handler, cacheDurationSeconds: 0);

            await client.GetEntityJsonAsync(EntityIdentifier);
            string json = await client.GetEntityJsonAsync(EntityIdentifier);

            Assert.That(json, Is.EqualTo(UpdatedEntityJson));
        }

        [Test]
        public async Task GivenAChangedEntity_WhenRevalidatingTwiceMore_ThenTheNewEntityTagIsUsed()
        {
            SequencedHttpMessageHandler handler = new(
                BuildOkResponse(EntityJson, EntityTag),
                BuildOkResponse(UpdatedEntityJson, UpdatedEntityTag),
                new HttpResponseMessage(HttpStatusCode.NotModified));
            WikiDataClient client = BuildClient(handler, cacheDurationSeconds: 0);

            await client.GetEntityJsonAsync(EntityIdentifier);
            await client.GetEntityJsonAsync(EntityIdentifier);
            await client.GetEntityJsonAsync(EntityIdentifier);

            Assert.That(handler.ReceivedEntityTags[2], Is.EqualTo(UpdatedEntityTag));
        }

        [Test]
        public async Task GivenAStaleCachedEntityAndARateLimitingResponse_WhenFetching_ThenTheCachedEntityIsReturned()
        {
            SequencedHttpMessageHandler handler = new(
                BuildOkResponse(EntityJson, EntityTag),
                new HttpResponseMessage(HttpStatusCode.TooManyRequests));
            WikiDataClient client = BuildClient(handler, cacheDurationSeconds: 0, maxRetries: 0);

            await client.GetEntityJsonAsync(EntityIdentifier);
            string json = await client.GetEntityJsonAsync(EntityIdentifier);

            Assert.That(json, Is.EqualTo(EntityJson));
        }

        [Test]
        public async Task GivenNoCachedEntityAndARateLimitingResponse_WhenFetching_ThenAnHttpRequestExceptionCarryingTheStatusIsThrown()
        {
            SequencedHttpMessageHandler handler = new(new HttpResponseMessage(HttpStatusCode.TooManyRequests));
            WikiDataClient client = BuildClient(handler, maxRetries: 0);

            HttpRequestException exception = (await Assert.ThrowsAsync<HttpRequestException>(
                async () => await client.GetEntityJsonAsync(EntityIdentifier)))!;

            Assert.That(exception.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
        }

        [Test]
        public async Task GivenARateLimitedEntity_WhenFetchingAgainWithinTheNegativeCacheWindow_ThenTheOriginIsNotContacted()
        {
            SequencedHttpMessageHandler handler = new(new HttpResponseMessage(HttpStatusCode.TooManyRequests));
            WikiDataClient client = BuildClient(handler, maxRetries: 0, negativeCacheDurationSeconds: 3600);

            await Assert.ThrowsAsync<HttpRequestException>(
                async () => await client.GetEntityJsonAsync(EntityIdentifier));

            HttpRequestException exception = (await Assert.ThrowsAsync<HttpRequestException>(
                async () => await client.GetEntityJsonAsync(EntityIdentifier)))!;

            Assert.That(exception.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
            Assert.That(handler.InvocationCount, Is.EqualTo(1));
        }

        [Test]
        public async Task GivenARateLimitedEntity_WhenTheNegativeCacheWindowElapses_ThenTheOriginIsContactedAgain()
        {
            SequencedHttpMessageHandler handler = new(
                new HttpResponseMessage(HttpStatusCode.TooManyRequests),
                BuildOkResponse(EntityJson, EntityTag));
            WikiDataClient client = BuildClient(handler, maxRetries: 0, negativeCacheDurationSeconds: 0.05);

            await Assert.ThrowsAsync<HttpRequestException>(
                async () => await client.GetEntityJsonAsync(EntityIdentifier));

            await Task.Delay(TimeSpan.FromMilliseconds(120));
            string json = await client.GetEntityJsonAsync(EntityIdentifier);

            Assert.That(json, Is.EqualTo(EntityJson));
            Assert.That(handler.InvocationCount, Is.EqualTo(2));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public async Task GivenTheNegativeCacheDisabled_WhenTheOriginRateLimits_ThenEveryRequestContactsTheOrigin(double negativeCacheDurationSeconds)
        {
            SequencedHttpMessageHandler handler = new(
                new HttpResponseMessage(HttpStatusCode.TooManyRequests),
                new HttpResponseMessage(HttpStatusCode.TooManyRequests));
            WikiDataClient client = BuildClient(handler, maxRetries: 0, negativeCacheDurationSeconds: negativeCacheDurationSeconds);

            await Assert.ThrowsAsync<HttpRequestException>(
                async () => await client.GetEntityJsonAsync(EntityIdentifier));
            await Assert.ThrowsAsync<HttpRequestException>(
                async () => await client.GetEntityJsonAsync(EntityIdentifier));

            Assert.That(handler.InvocationCount, Is.EqualTo(2));
        }

        [Test]
        public async Task GivenARateLimitFollowedByASuccessfulFetch_WhenFetchingAgain_ThenTheNegativeCacheEntryIsCleared()
        {
            SequencedHttpMessageHandler handler = new(
                new HttpResponseMessage(HttpStatusCode.TooManyRequests),
                BuildOkResponse(EntityJson, EntityTag),
                BuildOkResponse(UpdatedEntityJson, UpdatedEntityTag));
            WikiDataClient client = BuildClient(handler, cacheDurationSeconds: 0, maxRetries: 0, negativeCacheDurationSeconds: 0.05);

            await Assert.ThrowsAsync<HttpRequestException>(
                async () => await client.GetEntityJsonAsync(EntityIdentifier));

            await Task.Delay(TimeSpan.FromMilliseconds(120));
            await client.GetEntityJsonAsync(EntityIdentifier);

            string json = await client.GetEntityJsonAsync(EntityIdentifier);

            Assert.That(json, Is.EqualTo(UpdatedEntityJson));
            Assert.That(handler.InvocationCount, Is.EqualTo(3));
        }

        [Test]
        public async Task GivenAPersistentRateLimit_WhenRetriesAreExhausted_ThenTheOriginIsCalledOncePerAttempt()
        {
            SequencedHttpMessageHandler handler = new(
                new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Headers = { RetryAfter = RetryAfterDelta() } },
                new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Headers = { RetryAfter = RetryAfterDelta() } },
                new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Headers = { RetryAfter = RetryAfterDelta() } });
            WikiDataClient client = BuildClient(handler, maxRetries: 2);

            await Assert.ThrowsAsync<HttpRequestException>(
                async () => await client.GetEntityJsonAsync(EntityIdentifier));
            Assert.That(handler.InvocationCount, Is.EqualTo(3));
        }

        [Test]
        public async Task GivenATransientRateLimit_WhenTheRetrySucceeds_ThenTheEntityIsReturned()
        {
            SequencedHttpMessageHandler handler = new(
                new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Headers = { RetryAfter = RetryAfterDelta() } },
                BuildOkResponse(EntityJson, EntityTag));
            WikiDataClient client = BuildClient(handler, maxRetries: 3);

            string json = await client.GetEntityJsonAsync(EntityIdentifier);

            Assert.That(json, Is.EqualTo(EntityJson));
            Assert.That(handler.InvocationCount, Is.EqualTo(2));
        }

        [Test]
        public async Task GivenARateLimitWithADateRetryAfter_WhenRetrying_ThenTheDateHeaderIsHonoured()
        {
            int invocationCount = 0;
            StubHttpMessageHandler handler = new(_ =>
            {
                invocationCount++;

                if (invocationCount == 1)
                {
                    return new HttpResponseMessage(HttpStatusCode.TooManyRequests)
                    {
                        Headers = { RetryAfter = new RetryConditionHeaderValue(DateTimeOffset.UtcNow.AddMilliseconds(1)) }
                    };
                }

                return BuildOkResponse(EntityJson, EntityTag);
            });
            WikiDataClient client = BuildClient(handler, maxRetries: 1);

            string json = await client.GetEntityJsonAsync(EntityIdentifier);

            Assert.That(json, Is.EqualTo(EntityJson));
            Assert.That(invocationCount, Is.EqualTo(2));
        }

        [Test]
        public async Task GivenARateLimitWithADateRetryAfterInThePast_WhenRetrying_ThenTheBackoffFallbackIsUsed()
        {
            int invocationCount = 0;
            StubHttpMessageHandler handler = new(_ =>
            {
                invocationCount++;

                if (invocationCount == 1)
                {
                    return new HttpResponseMessage(HttpStatusCode.TooManyRequests)
                    {
                        Headers = { RetryAfter = new RetryConditionHeaderValue(DateTimeOffset.UtcNow.AddSeconds(-5)) }
                    };
                }

                return BuildOkResponse(EntityJson, EntityTag);
            });
            WikiDataClient client = BuildClient(handler, maxRetries: 1);

            string json = await client.GetEntityJsonAsync(EntityIdentifier);

            Assert.That(json, Is.EqualTo(EntityJson));
            Assert.That(invocationCount, Is.EqualTo(2));
        }

        [Test]
        public async Task GivenACachedEntityAndADateRetryAfterInThePast_WhenRateLimited_ThenTheStaleEntityIsReturned()
        {
            int invocationCount = 0;
            StubHttpMessageHandler handler = new(_ =>
            {
                invocationCount++;

                if (invocationCount == 1)
                {
                    return BuildOkResponse(EntityJson, EntityTag);
                }

                return new HttpResponseMessage(HttpStatusCode.TooManyRequests)
                {
                    Headers = { RetryAfter = new RetryConditionHeaderValue(DateTimeOffset.UtcNow.AddSeconds(-5)) }
                };
            });
            WikiDataClient client = BuildClient(handler, cacheDurationSeconds: 0, maxRetries: 0);

            await client.GetEntityJsonAsync(EntityIdentifier);
            string json = await client.GetEntityJsonAsync(EntityIdentifier);

            Assert.That(json, Is.EqualTo(EntityJson));
        }

        [Test]
        public async Task GivenARateLimitWithoutARetryAfterHeader_WhenRetrying_ThenAnExponentialBackoffIsUsed()
        {
            SequencedHttpMessageHandler handler = new(
                new HttpResponseMessage(HttpStatusCode.TooManyRequests),
                BuildOkResponse(EntityJson, EntityTag));
            WikiDataClient client = BuildClient(handler, maxRetries: 1);

            string json = await client.GetEntityJsonAsync(EntityIdentifier);

            Assert.That(json, Is.EqualTo(EntityJson));
            Assert.That(handler.InvocationCount, Is.EqualTo(2));
        }

        [Test]
        public async Task GivenARateLimitWithARetryAfterAboveTheCap_WhenRetrying_ThenTheDelayIsCapped()
        {
            SequencedHttpMessageHandler handler = new(
                new HttpResponseMessage(HttpStatusCode.TooManyRequests)
                {
                    Headers = { RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(10)) }
                },
                BuildOkResponse(EntityJson, EntityTag));
            WikiDataClient client = BuildClient(handler, maxRetries: 1, maxRetryDelaySeconds: 0.05);

            DateTime start = DateTime.UtcNow;
            string json = await client.GetEntityJsonAsync(EntityIdentifier);
            TimeSpan elapsed = DateTime.UtcNow - start;

            Assert.That(json, Is.EqualTo(EntityJson));
            Assert.That(elapsed, Is.LessThan(TimeSpan.FromSeconds(2)));
        }

        [Test]
        public async Task GivenARateLimitWithARetryAfterBelowTheCap_WhenRetrying_ThenTheDelayIsHonoured()
        {
            SequencedHttpMessageHandler handler = new(
                new HttpResponseMessage(HttpStatusCode.TooManyRequests)
                {
                    Headers = { RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromMilliseconds(100)) }
                },
                BuildOkResponse(EntityJson, EntityTag));
            WikiDataClient client = BuildClient(handler, maxRetries: 1, maxRetryDelaySeconds: 60);

            DateTime start = DateTime.UtcNow;
            await client.GetEntityJsonAsync(EntityIdentifier);
            TimeSpan elapsed = DateTime.UtcNow - start;

            Assert.That(elapsed, Is.GreaterThanOrEqualTo(TimeSpan.FromMilliseconds(90)));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public async Task GivenTheRetryDelayCapDisabled_WhenRetrying_ThenTheRetryAfterIsHonoured(double maxRetryDelaySeconds)
        {
            SequencedHttpMessageHandler handler = new(
                new HttpResponseMessage(HttpStatusCode.TooManyRequests)
                {
                    Headers = { RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromMilliseconds(100)) }
                },
                BuildOkResponse(EntityJson, EntityTag));
            WikiDataClient client = BuildClient(handler, maxRetries: 1, maxRetryDelaySeconds: maxRetryDelaySeconds);

            DateTime start = DateTime.UtcNow;
            await client.GetEntityJsonAsync(EntityIdentifier);
            TimeSpan elapsed = DateTime.UtcNow - start;

            Assert.That(elapsed, Is.GreaterThanOrEqualTo(TimeSpan.FromMilliseconds(90)));
        }

        [Test]
        public async Task GivenACachedEntityAndARetryAfterAboveTheCap_WhenRateLimited_ThenTheCappedRetrySucceeds()
        {
            SequencedHttpMessageHandler handler = new(
                BuildOkResponse(EntityJson, EntityTag),
                new HttpResponseMessage(HttpStatusCode.TooManyRequests)
                {
                    Headers = { RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(10)) }
                },
                BuildOkResponse(UpdatedEntityJson, UpdatedEntityTag));
            WikiDataClient client = BuildClient(handler, cacheDurationSeconds: 0, maxRetries: 1, maxRetryDelaySeconds: 0.05);

            await client.GetEntityJsonAsync(EntityIdentifier);

            DateTime start = DateTime.UtcNow;
            string json = await client.GetEntityJsonAsync(EntityIdentifier);
            TimeSpan elapsed = DateTime.UtcNow - start;

            Assert.That(json, Is.EqualTo(UpdatedEntityJson));
            Assert.That(elapsed, Is.LessThan(TimeSpan.FromSeconds(2)));
        }

        [TestCase(HttpStatusCode.BadRequest)]
        [TestCase(HttpStatusCode.NotFound)]
        [TestCase(HttpStatusCode.InternalServerError)]
        [TestCase(HttpStatusCode.BadGateway)]
        public async Task GivenANonSuccessResponse_WhenFetching_ThenAnHttpRequestExceptionCarryingTheStatusIsThrown(
            HttpStatusCode statusCode)
        {
            SequencedHttpMessageHandler handler = new(new HttpResponseMessage(statusCode));
            WikiDataClient client = BuildClient(handler);

            HttpRequestException exception = (await Assert.ThrowsAsync<HttpRequestException>(
                async () => await client.GetEntityJsonAsync(EntityIdentifier)))!;

            Assert.That(exception.StatusCode, Is.EqualTo(statusCode));
        }

        [TestCase(HttpStatusCode.BadRequest)]
        [TestCase(HttpStatusCode.NotFound)]
        public async Task GivenANonSuccessResponseAndACachedEntity_WhenFetching_ThenTheCachedEntityIsNotReturned(
            HttpStatusCode statusCode)
        {
            SequencedHttpMessageHandler handler = new(
                BuildOkResponse(EntityJson, EntityTag),
                new HttpResponseMessage(statusCode));
            WikiDataClient client = BuildClient(handler, cacheDurationSeconds: 0);

            await client.GetEntityJsonAsync(EntityIdentifier);

            await Assert.ThrowsAsync<HttpRequestException>(
                async () => await client.GetEntityJsonAsync(EntityIdentifier));
        }

        [Test]
        public async Task GivenAThrottledRequestRate_WhenFetchingRepeatedly_ThenTheRequestsAreSpaced()
        {
            SequencedHttpMessageHandler handler = new(
                BuildOkResponse(EntityJson, EntityTag),
                BuildOkResponse(EntityJson, EntityTag));
            WikiDataSettings wikiDataSettings = new()
            {
                MaxRetries = 3,
                RequestsPerSecond = 20,
                CacheDurationSeconds = 0
            };
            WikiDataClient client = new(wikiDataSettings, new HttpClient(handler));

            DateTime start = DateTime.UtcNow;
            await client.GetEntityJsonAsync(EntityIdentifier);
            await client.GetEntityJsonAsync(EntityIdentifier);
            TimeSpan elapsed = DateTime.UtcNow - start;

            Assert.That(elapsed, Is.GreaterThanOrEqualTo(TimeSpan.FromMilliseconds(40)));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public async Task GivenThrottlingDisabled_WhenFetchingRepeatedly_ThenNoMinimumIntervalIsEnforced(double requestsPerSecond)
        {
            SequencedHttpMessageHandler handler = new(
                BuildOkResponse(EntityJson, EntityTag),
                BuildOkResponse(EntityJson, EntityTag));
            WikiDataSettings wikiDataSettings = new()
            {
                MaxRetries = 3,
                RequestsPerSecond = requestsPerSecond,
                CacheDurationSeconds = 0
            };
            WikiDataClient client = new(wikiDataSettings, new HttpClient(handler));

            await client.GetEntityJsonAsync(EntityIdentifier);
            await client.GetEntityJsonAsync(EntityIdentifier);

            Assert.That(handler.InvocationCount, Is.EqualTo(2));
        }

        [TestCase(EntityIdentifier)]
        [TestCase("Q42")]
        [TestCase("Q310350")]
        public async Task GivenAnEntityIdentifier_WhenFetching_ThenTheIdentifierIsTemplatedIntoTheRequestUri(string wikiDataId)
        {
            StubHttpMessageHandler handler = new(_ => BuildOkResponse(EntityJson, EntityTag));
            WikiDataClient client = BuildClient(handler);

            await client.GetEntityJsonAsync(wikiDataId);

            Assert.That(
                handler.RequestUris[0].AbsoluteUri,
                Is.EqualTo($"https://www.wikidata.org/wiki/Special:EntityData/{wikiDataId}.json"));
        }

        [Test]
        public async Task GivenConcurrentFetchesForTheSameEntity_WhenFetching_ThenTheOriginIsCalledOnce()
        {
            DeferredHttpMessageHandler handler = new(() => BuildOkResponse(EntityJson, EntityTag));
            WikiDataClient client = new(new WikiDataSettings { RequestsPerSecond = 0 }, new HttpClient(handler));

            Task<string> firstFetch = client.GetEntityJsonAsync(EntityIdentifier);
            Task<string> secondFetch = client.GetEntityJsonAsync(EntityIdentifier);

            SpinWait.SpinUntil(() => handler.InvocationCount > 0, TimeSpan.FromSeconds(2));
            handler.Release();

            string[] results = await Task.WhenAll(firstFetch, secondFetch);

            Assert.That(results[0], Is.EqualTo(EntityJson));
            Assert.That(results[1], Is.EqualTo(EntityJson));
            Assert.That(handler.InvocationCount, Is.EqualTo(1));
        }

        [Test]
        public async Task GivenConcurrentFetchesForTheSameEntity_WhenTheFetchFails_ThenEveryCallerReceivesTheFailure()
        {
            DeferredHttpMessageHandler handler = new(() => new HttpResponseMessage(HttpStatusCode.BadRequest));
            WikiDataClient client = new(new WikiDataSettings { RequestsPerSecond = 0 }, new HttpClient(handler));

            Task<string> firstFetch = client.GetEntityJsonAsync(EntityIdentifier);
            Task<string> secondFetch = client.GetEntityJsonAsync(EntityIdentifier);

            SpinWait.SpinUntil(() => handler.InvocationCount > 0, TimeSpan.FromSeconds(2));
            handler.Release();

            Task firstOutcome = firstFetch.ContinueWith(task => task);
            Task secondOutcome = secondFetch.ContinueWith(task => task);

            await Task.WhenAll(firstOutcome, secondOutcome);

            HttpRequestException firstException = (HttpRequestException)firstFetch.Exception.InnerException!;
            HttpRequestException secondException = (HttpRequestException)secondFetch.Exception.InnerException!;

            Assert.That(firstException.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(secondException.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test]
        public async Task GivenAFailedFetch_WhenFetchingAgain_ThenTheOriginIsRetriedRatherThanTheFailureBeingRetained()
        {
            DeferredHttpMessageHandler handler = new(() => new HttpResponseMessage(HttpStatusCode.BadRequest));
            WikiDataClient client = new(new WikiDataSettings { RequestsPerSecond = 0 }, new HttpClient(handler));

            Task<string> failedFetch = client.GetEntityJsonAsync(EntityIdentifier);

            SpinWait.SpinUntil(() => handler.InvocationCount > 0, TimeSpan.FromSeconds(2));
            handler.Release();

            try
            {
                await failedFetch;
            }
            catch (HttpRequestException)
            {
            }

            await Assert.ThrowsAsync<HttpRequestException>(
                async () => await client.GetEntityJsonAsync(EntityIdentifier));

            Assert.That(handler.InvocationCount, Is.EqualTo(2));
        }

        [Test]
        public async Task GivenConcurrentFetchesForDifferentEntities_WhenFetching_ThenEachEntityIsFetchedSeparately()
        {
            DeferredHttpMessageHandler handler = new(() => BuildOkResponse(EntityJson, EntityTag));
            WikiDataClient client = new(new WikiDataSettings { RequestsPerSecond = 0 }, new HttpClient(handler));

            Task<string> firstFetch = client.GetEntityJsonAsync(EntityIdentifier);
            Task<string> secondFetch = client.GetEntityJsonAsync("Q42");

            SpinWait.SpinUntil(() => handler.InvocationCount == 2, TimeSpan.FromSeconds(2));
            handler.Release();

            await Task.WhenAll(firstFetch, secondFetch);

            Assert.That(handler.InvocationCount, Is.EqualTo(2));
        }

        private static WikiDataClient BuildClient(
            RecordingHttpMessageHandler handler,
            int cacheDurationSeconds = 86400,
            int maxRetries = 3,
            double maxRetryDelaySeconds = 60,
            double negativeCacheDurationSeconds = 0)
        {
            WikiDataSettings wikiDataSettings = new()
            {
                MaxRetries = maxRetries,
                MaxRetryDelaySeconds = maxRetryDelaySeconds,
                NegativeCacheDurationSeconds = negativeCacheDurationSeconds,
                RequestsPerSecond = 0,
                CacheDurationSeconds = cacheDurationSeconds
            };

            return new WikiDataClient(wikiDataSettings, new HttpClient(handler));
        }

        private static HttpResponseMessage BuildOkResponse(string json, string entityTag)
        {
            HttpResponseMessage response = new(HttpStatusCode.OK)
            {
                Content = new StringContent(json)
            };
            response.Headers.ETag = new EntityTagHeaderValue(entityTag);

            return response;
        }

        private static RetryConditionHeaderValue RetryAfterDelta()
            => new(TimeSpan.FromMilliseconds(1));
    }
}
