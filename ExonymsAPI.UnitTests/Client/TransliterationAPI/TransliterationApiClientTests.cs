using System.Net.Http;
using System.Threading.Tasks;

using Moq;

using NUnit.Framework;

using NuciAPI.Client;
using NuciAPI.Responses;

using ExonymsAPI.Client.TransliterationAPI;
using ExonymsAPI.Client.TransliterationAPI.Requests;
using ExonymsAPI.Client.TransliterationAPI.Responses;

namespace ExonymsAPI.UnitTests.Client.TransliterationAPI
{
    public sealed class TransliterationApiClientTests
    {
        private Mock<INuciApiClient> nuciApiClientMock = null!;
        private TransliterationApiClient transliterationApiClient = null!;

        [SetUp]
        public void SetUp()
        {
            nuciApiClientMock = new Mock<INuciApiClient>();
            transliterationApiClient = new TransliterationApiClient(nuciApiClientMock.Object);
        }

        [TestCase("de")]
        [TestCase("fr")]
        [TestCase("en")]
        [TestCase("ro")]
        public async Task GivenALanguageThatDoesNotNeedTransliteration_WhenTransliterating_ThenTheNameIsReturnedUnchanged(
            string languageCode)
        {
            string result = await transliterationApiClient.Transliterate(languageCode, "Bucharest");

            Assert.That(result, Is.EqualTo("Bucharest"));
            nuciApiClientMock.Verify(
                x => x.SendRequestAsync<GetTransliterationsRequest, NuciApiContentResponse<TransliterationResponseContent>>(
                    It.IsAny<HttpMethod>(),
                    It.IsAny<GetTransliterationsRequest>(),
                    It.IsAny<string>()),
                Times.Never);
        }

        [TestCase("ru")]
        [TestCase("el")]
        [TestCase("ja")]
        [TestCase("zh")]
        [TestCase("sr-ec")]
        [TestCase("tt-cyrl")]
        public async Task GivenALanguageThatNeedsTransliteration_WhenTransliterating_ThenTheApiResultIsReturned(
            string languageCode)
        {
            nuciApiClientMock
                .Setup(x => x.SendRequestAsync<GetTransliterationsRequest, NuciApiContentResponse<TransliterationResponseContent>>(
                    It.IsAny<HttpMethod>(),
                    It.IsAny<GetTransliterationsRequest>(),
                    It.IsAny<string>()))
                .ReturnsAsync(new NuciApiContentResponse<TransliterationResponseContent>(
                    new TransliterationResponseContent { Text = "Transliterated" }));

            string result = await transliterationApiClient.Transliterate(languageCode, "Москва");

            Assert.That(result, Is.EqualTo("Transliterated"));
        }

        [TestCase("ru")]
        [TestCase("el")]
        public async Task GivenALanguageThatNeedsTransliteration_WhenTransliterating_ThenTheRequestCarriesTheLanguageAndText(
            string languageCode)
        {
            GetTransliterationsRequest capturedRequest = null!;

            nuciApiClientMock
                .Setup(x => x.SendRequestAsync<GetTransliterationsRequest, NuciApiContentResponse<TransliterationResponseContent>>(
                    It.IsAny<HttpMethod>(),
                    It.IsAny<GetTransliterationsRequest>(),
                    It.IsAny<string>()))
                .Callback<HttpMethod, GetTransliterationsRequest, string>((_, request, _) => capturedRequest = request)
                .ReturnsAsync(new NuciApiContentResponse<TransliterationResponseContent>(
                    new TransliterationResponseContent { Text = "Transliterated" }));

            await transliterationApiClient.Transliterate(languageCode, "Москва");

            Assert.That(capturedRequest, Is.Not.Null);
            Assert.That(capturedRequest.Language, Is.EqualTo(languageCode));
            Assert.That(capturedRequest.Text, Is.EqualTo("Москва"));
        }

        [Test]
        public async Task GivenALanguageThatNeedsTransliteration_WhenTransliterating_ThenTheDropdownEndpointIsUsed()
        {
            nuciApiClientMock
                .Setup(x => x.SendRequestAsync<GetTransliterationsRequest, NuciApiContentResponse<TransliterationResponseContent>>(
                    It.IsAny<HttpMethod>(),
                    It.IsAny<GetTransliterationsRequest>(),
                    It.IsAny<string>()))
                .ReturnsAsync(new NuciApiContentResponse<TransliterationResponseContent>(
                    new TransliterationResponseContent { Text = "Transliterated" }));

            await transliterationApiClient.Transliterate("ru", "Москва");

            nuciApiClientMock.Verify(
                x => x.SendRequestAsync<GetTransliterationsRequest, NuciApiContentResponse<TransliterationResponseContent>>(
                    It.IsAny<HttpMethod>(),
                    It.IsAny<GetTransliterationsRequest>(),
                    "transliteration"),
                Times.Once);
        }

        [Test]
        public async Task GivenAnUnsuccessfulResponse_WhenTransliterating_ThenTheOriginalNameIsReturned()
        {
            nuciApiClientMock
                .Setup(x => x.SendRequestAsync<GetTransliterationsRequest, NuciApiContentResponse<TransliterationResponseContent>>(
                    It.IsAny<HttpMethod>(),
                    It.IsAny<GetTransliterationsRequest>(),
                    It.IsAny<string>()))
                .ReturnsAsync(NuciApiErrorResponse.Default);

            string result = await transliterationApiClient.Transliterate("ru", "Москва");

            Assert.That(result, Is.EqualTo("Москва"));
        }

        [Test]
        public async Task GivenAnEmptyContent_WhenTransliterating_ThenTheOriginalNameIsReturned()
        {
            nuciApiClientMock
                .Setup(x => x.SendRequestAsync<GetTransliterationsRequest, NuciApiContentResponse<TransliterationResponseContent>>(
                    It.IsAny<HttpMethod>(),
                    It.IsAny<GetTransliterationsRequest>(),
                    It.IsAny<string>()))
                .ReturnsAsync(new NuciApiContentResponse<TransliterationResponseContent>(null!));

            string result = await transliterationApiClient.Transliterate("ru", "Москва");

            Assert.That(result, Is.EqualTo("Москва"));
        }

        [TestCase("")]
        [TestCase("   ")]
        public async Task GivenABlankTransliteratedText_WhenTransliterating_ThenTheOriginalNameIsReturned(
            string transliteratedText)
        {
            nuciApiClientMock
                .Setup(x => x.SendRequestAsync<GetTransliterationsRequest, NuciApiContentResponse<TransliterationResponseContent>>(
                    It.IsAny<HttpMethod>(),
                    It.IsAny<GetTransliterationsRequest>(),
                    It.IsAny<string>()))
                .ReturnsAsync(new NuciApiContentResponse<TransliterationResponseContent>(
                    new TransliterationResponseContent { Text = transliteratedText }));

            string result = await transliterationApiClient.Transliterate("ru", "Москва");

            Assert.That(result, Is.EqualTo("Москва"));
        }
    }
}