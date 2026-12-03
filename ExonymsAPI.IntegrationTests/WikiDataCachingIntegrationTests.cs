using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

using FluentAssertions;

using NUnit.Framework;

using ExonymsAPI.Configuration;

namespace ExonymsAPI.IntegrationTests
{
    [TestFixture]
    public sealed class WikiDataCachingIntegrationTests
    {
        private const string EntityIdentifier = "Q123";
        private const string EntityJson = "{\"entities\":{\"Q123\":{\"labels\":{\"en\":{\"value\":\"Enada\"}},\"sitelinks\":{}}}}";
        private const string UpdatedEntityJson = "{\"entities\":{\"Q123\":{\"labels\":{\"en\":{\"value\":\"Dezmir\"}},\"sitelinks\":{}}}}";
        private const string EntityTag = "\"etag-1\"";
        private const string UpdatedEntityTag = "\"etag-2\"";

        [Test]
        public async Task GivenAConfiguredCache_WhenTheSameEntityIsRequestedTwice_ThenTheOriginIsContactedOnce()
        {
            QueuedCountingHttpMessageHandler handler = new();
            handler.Enqueue(BuildOkResponse(EntityJson, EntityTag));
            WikiDataApiFactory factory = new(handler, BuildSettings(cacheDurationSeconds: 3600, maxRetries: 3));
            using HttpClient client = factory.CreateClient();

            await client.GetAsync($"/exonyms?wikiDataId={EntityIdentifier}");
            await client.GetAsync($"/exonyms?wikiDataId={EntityIdentifier}");

            handler.InvocationCount.Should().Be(1);
        }

        [Test]
        public async Task GivenAConfiguredCache_WhenTheEntityIsUnchanged_ThenTheValueIsServedFromTheCache()
        {
            QueuedCountingHttpMessageHandler handler = new();
            handler.Enqueue(BuildOkResponse(EntityJson, EntityTag));
            WikiDataApiFactory factory = new(handler, BuildSettings(cacheDurationSeconds: 3600, maxRetries: 3));
            using HttpClient client = factory.CreateClient();

            await client.GetAsync($"/exonyms?wikiDataId={EntityIdentifier}");
            HttpResponseMessage response = await client.GetAsync($"/exonyms?wikiDataId={EntityIdentifier}");
            string body = await response.Content.ReadAsStringAsync();

            body.Should().Contain("Enada");
            handler.InvocationCount.Should().Be(1);
        }

        [Test]
        public async Task GivenAnExpiredCache_WhenTheOriginReturnsNotModified_ThenTheCachedValueIsReturned()
        {
            QueuedCountingHttpMessageHandler handler = new();
            handler.Enqueue(BuildOkResponse(EntityJson, EntityTag));
            handler.Enqueue(new HttpResponseMessage(HttpStatusCode.NotModified));
            WikiDataApiFactory factory = new(handler, BuildSettings(cacheDurationSeconds: 0, maxRetries: 3));
            using HttpClient client = factory.CreateClient();

            await client.GetAsync($"/exonyms?wikiDataId={EntityIdentifier}");
            HttpResponseMessage response = await client.GetAsync($"/exonyms?wikiDataId={EntityIdentifier}");
            string body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            body.Should().Contain("Enada");
            handler.InvocationCount.Should().Be(2);
        }

        [Test]
        public async Task GivenAnExpiredCache_WhenTheEntityChanged_ThenTheUpdatedValueIsReturned()
        {
            QueuedCountingHttpMessageHandler handler = new();
            handler.Enqueue(BuildOkResponse(EntityJson, EntityTag));
            handler.Enqueue(BuildOkResponse(UpdatedEntityJson, UpdatedEntityTag));
            WikiDataApiFactory factory = new(handler, BuildSettings(cacheDurationSeconds: 0, maxRetries: 3));
            using HttpClient client = factory.CreateClient();

            await client.GetAsync($"/exonyms?wikiDataId={EntityIdentifier}");
            HttpResponseMessage response = await client.GetAsync($"/exonyms?wikiDataId={EntityIdentifier}");
            string body = await response.Content.ReadAsStringAsync();

            body.Should().Contain("Dezmir");
            body.Should().NotContain("Enada");
        }

        [Test]
        public async Task GivenNoCachedEntity_WhenTheOriginRateLimits_ThenAServiceUnavailableResponseIsReturned()
        {
            QueuedCountingHttpMessageHandler handler = new();
            handler.Enqueue(new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Headers = { RetryAfter = RetryAfterZero() } });
            WikiDataApiFactory factory = new(handler, BuildSettings(cacheDurationSeconds: 3600, maxRetries: 0));
            using HttpClient client = factory.CreateClient();

            HttpResponseMessage response = await client.GetAsync($"/exonyms?wikiDataId={EntityIdentifier}");

            response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        }

        [Test]
        public async Task GivenNoCachedEntity_WhenTheOriginFails_ThenAServiceUnavailableResponseIsReturned()
        {
            QueuedCountingHttpMessageHandler handler = new();
            handler.Enqueue(new HttpResponseMessage(HttpStatusCode.NotFound));
            WikiDataApiFactory factory = new(handler, BuildSettings(cacheDurationSeconds: 3600, maxRetries: 0));
            using HttpClient client = factory.CreateClient();

            HttpResponseMessage response = await client.GetAsync($"/exonyms?wikiDataId={EntityIdentifier}");

            response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        }

        [Test]
        public async Task GivenAStaleCachedEntity_WhenTheOriginRateLimits_ThenTheStaleValueIsServed()
        {
            QueuedCountingHttpMessageHandler handler = new();
            handler.Enqueue(BuildOkResponse(EntityJson, EntityTag));
            handler.Enqueue(new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Headers = { RetryAfter = RetryAfterZero() } });
            WikiDataApiFactory factory = new(handler, BuildSettings(cacheDurationSeconds: 0, maxRetries: 0));
            using HttpClient client = factory.CreateClient();

            await client.GetAsync($"/exonyms?wikiDataId={EntityIdentifier}");
            HttpResponseMessage response = await client.GetAsync($"/exonyms?wikiDataId={EntityIdentifier}");
            string body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            body.Should().Contain("Enada");
        }

        [Test]
        public async Task GivenACachedEntity_WhenServed_ThenTheResponseIsSuccessfulAndSigned()
        {
            QueuedCountingHttpMessageHandler handler = new();
            handler.Enqueue(BuildOkResponse(EntityJson, EntityTag));
            WikiDataApiFactory factory = new(handler, BuildSettings(cacheDurationSeconds: 3600, maxRetries: 3));
            using HttpClient client = factory.CreateClient();

            HttpResponseMessage response = await client.GetAsync($"/exonyms?wikiDataId={EntityIdentifier}");
            JsonNode body = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;

            body["success"]!.GetValue<bool>().Should().BeTrue();
            body["hmac"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        }

        private static WikiDataSettings BuildSettings(int cacheDurationSeconds, int maxRetries)
            => new()
            {
                MaxRetries = maxRetries,
                NegativeCacheDurationSeconds = 0,
                RequestsPerSecond = 0,
                CacheDurationSeconds = cacheDurationSeconds
            };

        private static HttpResponseMessage BuildOkResponse(string json, string entityTag)
        {
            HttpResponseMessage response = new(HttpStatusCode.OK)
            {
                Content = new StringContent(json)
            };
            response.Headers.ETag = new EntityTagHeaderValue(entityTag);

            return response;
        }

        private static RetryConditionHeaderValue RetryAfterZero()
            => new(TimeSpan.FromMilliseconds(1));
    }
}
