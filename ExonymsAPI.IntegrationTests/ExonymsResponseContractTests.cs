using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

using FluentAssertions;

using NUnit.Framework;

namespace ExonymsAPI.IntegrationTests
{
    [TestFixture]
    public sealed class ExonymsResponseContractTests
    {
        private const string BothIdentifiersPath = "/exonyms?geoNamesId=310350&wikiDataId=Q310350";

        private readonly ExonymsApiFactory factory = new();
        private readonly HttpClient client;

        public ExonymsResponseContractTests()
        {
            client = factory.CreateClient();
        }

        [OneTimeTearDown]
        public void OneTimeTearDown()
        {
            client.Dispose();
            factory.Dispose();
        }

        [Test]
        public async Task GivenBothIdentifiers_WhenGettingExonyms_ThenResponseIsJson()
        {
            using HttpResponseMessage response = await client.GetAsync(BothIdentifiersPath);

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        }

        [Test]
        public async Task GivenBothIdentifiers_WhenGettingExonyms_ThenSuccessMetadataIsReturned()
        {
            JsonNode body = await ReadBodyAsync(BothIdentifiersPath);

            body["success"]!.GetValue<bool>().Should().BeTrue();
            body["code"]!.GetValue<string>().Should().Be("SUCCESS");
            body["message"]!.GetValue<string>().Should().Be("Operation completed successfully.");
        }

        [Test]
        public async Task GivenBothIdentifiers_WhenGettingExonyms_ThenCountMatchesNumberOfNames()
        {
            JsonNode body = await ReadBodyAsync(BothIdentifiersPath);

            JsonObject names = body["names"]!.AsObject();

            names.Count.Should().BeGreaterThan(0);
            body["count"]!.GetValue<int>().Should().Be(names.Count);
        }

        [Test]
        public async Task GivenBothIdentifiers_WhenGettingExonyms_ThenNamesAreAlphabeticallyOrdered()
        {
            JsonNode body = await ReadBodyAsync(BothIdentifiersPath);

            string[] languages = body["names"]!.AsObject().Select(name => name.Key).ToArray();

            languages.Should().BeInAscendingOrder(StringComparer.Ordinal);
        }

        [Test]
        public async Task GivenBothIdentifiers_WhenGettingExonyms_ThenEveryNameHasOriginalAndProcessedValue()
        {
            JsonNode body = await ReadBodyAsync(BothIdentifiersPath);

            foreach (KeyValuePair<string, JsonNode?> name in body["names"]!.AsObject())
            {
                JsonObject nameDetails = name.Value!.AsObject();

                nameDetails["originalValue"].Should().NotBeNull();
                nameDetails["value"].Should().NotBeNull();
            }
        }

        [TestCase("/exonyms?geoNamesId=310350", "GeoNamesDefault")]
        [TestCase("/exonyms?wikiDataId=Q310350", "WikiDataDefault")]
        [TestCase("/exonyms?geoNamesId=310350&wikiDataId=Q310350", "WikiDataDefault")]
        public async Task GivenIdentifiers_WhenGettingExonyms_ThenExpectedDefaultNameIsReturned(
            string requestUri,
            string expectedDefaultName)
        {
            JsonNode body = await ReadBodyAsync(requestUri);

            body["defaultName"]!.GetValue<string>().Should().Be(expectedDefaultName);
        }

        [Test]
        public async Task GivenTheSameRequest_WhenRepeated_ThenTheSignatureIsIdentical()
        {
            JsonNode firstBody = await ReadBodyAsync(BothIdentifiersPath);
            JsonNode secondBody = await ReadBodyAsync(BothIdentifiersPath);

            string firstSignature = firstBody["hmac"]!.GetValue<string>();
            string secondSignature = secondBody["hmac"]!.GetValue<string>();

            firstSignature.Should().NotBeNullOrWhiteSpace();
            secondSignature.Should().Be(firstSignature);
        }

        [Test]
        public async Task GivenDifferentLocations_WhenGettingExonyms_ThenTheSignaturesDiffer()
        {
            JsonNode geoNamesBody = await ReadBodyAsync("/exonyms?geoNamesId=310350");
            JsonNode wikiDataBody = await ReadBodyAsync("/exonyms?wikiDataId=Q310350");

            string geoNamesSignature = geoNamesBody["hmac"]!.GetValue<string>();
            string wikiDataSignature = wikiDataBody["hmac"]!.GetValue<string>();

            geoNamesSignature.Should().NotBeNullOrWhiteSpace();
            wikiDataSignature.Should().NotBeNullOrWhiteSpace();
            wikiDataSignature.Should().NotBe(geoNamesSignature);
        }

        [Test]
        public async Task GivenNoIdentifiers_WhenGettingExonyms_ThenErrorMetadataIsReturned()
        {
            using HttpResponseMessage response = await client.GetAsync("/exonyms");

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            JsonNode body = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;

            body["success"]!.GetValue<bool>().Should().BeFalse();
            body["code"]!.GetValue<string>().Should().Be("ERROR");
            body["message"]!.GetValue<string>().Should().Be("At least one of geoNamesId or wikiDataId must be provided.");
            (body["hmac"] is null).Should().BeTrue();
        }

        [TestCase("/exonyms?geoNamesId=")]
        [TestCase("/exonyms?wikiDataId=")]
        [TestCase("/exonyms?geoNamesId=&wikiDataId=")]
        [TestCase("/exonyms?geoNamesId=%20&wikiDataId=%20")]
        public async Task GivenBlankIdentifiers_WhenGettingExonyms_ThenReturnsBadRequest(string requestUri)
        {
            using HttpResponseMessage response = await client.GetAsync(requestUri);

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            JsonNode body = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;

            body["success"]!.GetValue<bool>().Should().BeFalse();
            body["code"]!.GetValue<string>().Should().Be("ERROR");
        }

        private async Task<JsonNode> ReadBodyAsync(string requestUri)
        {
            using HttpResponseMessage response = await client.GetAsync(requestUri);

            response.StatusCode.Should().Be(HttpStatusCode.OK);

            return JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        }
    }
}