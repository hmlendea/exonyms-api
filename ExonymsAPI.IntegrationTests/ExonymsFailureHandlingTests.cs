using System.Net;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

using FluentAssertions;

using NUnit.Framework;

namespace ExonymsAPI.IntegrationTests
{
    [TestFixture]
    public sealed class ExonymsFailureHandlingTests
    {
        private readonly ExonymsApiFactory factory = new();
        private readonly HttpClient client;

        public ExonymsFailureHandlingTests()
        {
            client = factory.CreateClient();
        }

        [OneTimeTearDown]
        public void OneTimeTearDown()
        {
            client.Dispose();
            factory.Dispose();
        }

        [TestCase("/exonyms?geoNamesId=613")]
        [TestCase("/exonyms?geoNamesId=873")]
        [TestCase("/exonyms?wikiDataId=Q613")]
        public async Task GivenAFailingGatherer_WhenGettingExonyms_ThenReturnsInternalServerError(
            string requestUri)
        {
            using HttpResponseMessage response = await client.GetAsync(requestUri);

            response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
            response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");

            JsonNode body = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;

            body["success"]!.GetValue<bool>().Should().BeFalse();
            body["code"]!.GetValue<string>().Should().Be("INTERNAL_SERVER_ERROR");
            (body["hmac"] is null).Should().BeTrue();
        }

        [Test]
        public async Task GivenAnUnknownRoute_WhenRequesting_ThenReturnsNotFound()
        {
            using HttpResponseMessage response = await client.GetAsync("/unknown-endpoint");

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Test]
        public async Task GivenAnUnsupportedMethod_WhenRequestingExonyms_ThenReturnsMethodNotAllowed()
        {
            using StringContent content = new(string.Empty);

            using HttpResponseMessage response = await client.PostAsync("/exonyms", content);

            response.StatusCode.Should().Be(HttpStatusCode.MethodNotAllowed);
        }

        [TestCase("/exonyms?geoNamesId=310350")]
        [TestCase("/Exonyms?wikiDataId=Q310350")]
        public async Task GivenAnyRouteCasing_WhenGettingExonyms_ThenTheEndpointIsReached(string requestUri)
        {
            using HttpResponseMessage response = await client.GetAsync(requestUri);

            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }
    }
}