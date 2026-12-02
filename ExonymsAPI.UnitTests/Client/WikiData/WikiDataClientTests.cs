using System.Collections.Generic;
using System.Linq;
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

        [Test]
        public async Task GivenNoCachedEntity_WhenFetching_ThenTheEntityIsRequestedAndReturned()
        {
            RecordingHandler handler = new(CreateOkResponse(EntityJson, EntityTag));
            WikiDataClient client = CreateClient(handler);

            string json = await client.GetEntityJsonAsync("Q123");

            Assert.That(json, Is.EqualTo(EntityJson));
            Assert.That(handler.InvocationCount, Is.EqualTo(1));
        }

        [Test]
        public async Task GivenAFreshCachedEntity_WhenFetching_ThenNoSecondRequestIsSent()
        {
            RecordingHandler handler = new(CreateOkResponse(EntityJson, EntityTag));
            WikiDataClient client = CreateClient(handler);

            await client.GetEntityJsonAsync("Q123");
            string json = await client.GetEntityJsonAsync("Q123");

            Assert.That(json, Is.EqualTo(EntityJson));
            Assert.That(handler.InvocationCount, Is.EqualTo(1));
        }

        [Test]
        public async Task GivenAStaleCachedEntityAndANotModifiedResponse_WhenFetching_ThenTheCachedEntityIsReturned()
        {
            RecordingHandler handler = new(
                CreateOkResponse(EntityJson, EntityTag),
                new HttpResponseMessage(HttpStatusCode.NotModified));
            WikiDataClient client = CreateClient(handler, cacheDurationSeconds: 0);

            await client.GetEntityJsonAsync("Q123");
            string json = await client.GetEntityJsonAsync("Q123");

            Assert.That(json, Is.EqualTo(EntityJson));
            Assert.That(handler.InvocationCount, Is.EqualTo(2));
            Assert.That(handler.ReceivedEntityTags[1], Is.EqualTo(EntityTag));
        }

        [Test]
        public async Task GivenAStaleCachedEntityAndARateLimitingResponse_WhenFetching_ThenTheCachedEntityIsReturned()
        {
            RecordingHandler handler = new(
                CreateOkResponse(EntityJson, EntityTag),
                new HttpResponseMessage(HttpStatusCode.TooManyRequests));
            WikiDataClient client = CreateClient(handler, cacheDurationSeconds: 0, maxRetries: 0);

            await client.GetEntityJsonAsync("Q123");
            string json = await client.GetEntityJsonAsync("Q123");

            Assert.That(json, Is.EqualTo(EntityJson));
        }

        [Test]
        public async Task GivenAChangedEntity_WhenRevalidating_ThenTheUpdatedEntityIsReturned()
        {
            RecordingHandler handler = new(
                CreateOkResponse(EntityJson, EntityTag),
                CreateOkResponse(UpdatedEntityJson, EntityTag));
            WikiDataClient client = CreateClient(handler, cacheDurationSeconds: 0);

            await client.GetEntityJsonAsync("Q123");
            string json = await client.GetEntityJsonAsync("Q123");

            Assert.That(json, Is.EqualTo(UpdatedEntityJson));
            Assert.That(handler.ReceivedEntityTags[1], Is.EqualTo(EntityTag));
        }

        [Test]
        public async Task GivenNoCachedEntityAndARateLimitingResponse_WhenFetching_ThenAnHttpRequestExceptionIsThrown()
        {
            RecordingHandler handler = new(new HttpResponseMessage(HttpStatusCode.TooManyRequests));
            WikiDataClient client = CreateClient(handler, maxRetries: 0);

            HttpRequestException exception = await Assert.ThrowsAsync<HttpRequestException>(
                async () => await client.GetEntityJsonAsync("Q123"));

            Assert.That(exception.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
        }

        [Test]
        public async Task GivenANotFoundResponse_WhenFetching_ThenAnHttpRequestExceptionIsThrown()
        {
            RecordingHandler handler = new(new HttpResponseMessage(HttpStatusCode.NotFound));
            WikiDataClient client = CreateClient(handler, maxRetries: 0);

            HttpRequestException exception = await Assert.ThrowsAsync<HttpRequestException>(
                async () => await client.GetEntityJsonAsync("Q123"));

            Assert.That(exception.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        }

        private static WikiDataClient CreateClient(
            RecordingHandler handler,
            int cacheDurationSeconds = 86400,
            int maxRetries = 3)
        {
            WikiDataSettings wikiDataSettings = new()
            {
                MaxRetries = maxRetries,
                RequestsPerSecond = 0,
                CacheDurationSeconds = cacheDurationSeconds
            };

            return new WikiDataClient(wikiDataSettings, new HttpClient(handler));
        }

        private static HttpResponseMessage CreateOkResponse(string json, string entityTag)
        {
            HttpResponseMessage response = new(HttpStatusCode.OK)
            {
                Content = new StringContent(json)
            };
            response.Headers.ETag = new EntityTagHeaderValue(entityTag);

            return response;
        }

        private sealed class RecordingHandler(params HttpResponseMessage[] responses) : HttpMessageHandler
        {
            private readonly Queue<HttpResponseMessage> responses = new(responses);

            public int InvocationCount { get; private set; }

            public IList<string> ReceivedEntityTags { get; } = new List<string>();

            protected override Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken)
            {
                InvocationCount++;

                string entityTag = request.Headers.IfNoneMatch.Count > 0
                    ? request.Headers.IfNoneMatch.First().Tag
                    : string.Empty;
                ReceivedEntityTags.Add(entityTag);

                return Task.FromResult(responses.Dequeue());
            }
        }
    }
}
