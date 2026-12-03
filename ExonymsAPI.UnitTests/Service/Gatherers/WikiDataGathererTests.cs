using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using ExonymsAPI.Client.TransliterationAPI;
using ExonymsAPI.Client.WikiData;
using ExonymsAPI.Logging;
using ExonymsAPI.Service.Gatherers;
using ExonymsAPI.Service.Models;
using ExonymsAPI.Service.Processors;
using Moq;
using NUnit.Framework;
using NuciLog.Core;

namespace ExonymsAPI.UnitTests.Service.Gatherers
{
    public sealed class WikiDataGathererTests
    {
        private Mock<INameNormaliser> nameNormaliserMock;
        private Mock<ITransliterationApiClient> transliterationApiClientMock;
        private Mock<IWikiDataClient> wikiDataClientMock;
        private Mock<ILogger> loggerMock;
        private WikiDataGatherer wikiDataGatherer;

        [SetUp]
        public void SetUp()
        {
            nameNormaliserMock = new Mock<INameNormaliser>();
            transliterationApiClientMock = new Mock<ITransliterationApiClient>();
            wikiDataClientMock = new Mock<IWikiDataClient>();
            loggerMock = new Mock<ILogger>();

            nameNormaliserMock
                .Setup(x => x.Normalise(It.IsAny<string>(), It.IsAny<string>()))
                .Returns((string _, string name) => name);
            transliterationApiClientMock
                .Setup(x => x.Transliterate(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync((string _, string name) => name);

            wikiDataGatherer = new WikiDataGatherer(
                nameNormaliserMock.Object,
                transliterationApiClientMock.Object,
                wikiDataClientMock.Object,
                loggerMock.Object);
        }

        [Test]
        public void GivenDefaultNameLanguageCode_WhenChecking_ThenItIsEn()
        {
            Assert.That(WikiDataGatherer.DefaultNameLanguageCode, Is.EqualTo("en"));
        }

        [Test]
        public void GivenJsonWithLabels_WhenParsing_ThenNamesAreExtracted()
        {
            string json = @"{
                ""entities"": {
                    ""Q123"": {
                        ""labels"": {
                            ""en"": { ""value"": ""Test City"" },
                            ""de"": { ""value"": ""Test Stadt"" },
                            ""fr"": { ""value"": ""Test Ville"" }
                        },
                        ""sitelinks"": {}
                    }
                }
            }";

            JsonNode data = JsonNode.Parse(json);
            JsonObject entities = data["entities"].AsObject();
            JsonObject entity = entities["Q123"].AsObject();
            JsonObject labels = entity["labels"].AsObject();

            Assert.That(labels.Count, Is.EqualTo(3));
            Assert.That(labels["en"]["value"].GetValue<string>(), Is.EqualTo("Test City"));
            Assert.That(labels["de"]["value"].GetValue<string>(), Is.EqualTo("Test Stadt"));
            Assert.That(labels["fr"]["value"].GetValue<string>(), Is.EqualTo("Test Ville"));
        }

        [Test]
        public void GivenJsonWithSitelinks_WhenParsing_ThenSitelinksAreExtracted()
        {
            string json = @"{
                ""entities"": {
                    ""Q123"": {
                        ""labels"": {
                            ""en"": { ""value"": ""Test City"" }
                        },
                        ""sitelinks"": {
                            ""dewiki"": { ""title"": ""Test Stadt"" },
                            ""frwiki"": { ""title"": ""Test Ville"" },
                            ""enwiki"": { ""title"": ""Test City"" }
                        }
                    }
                }
            }";

            JsonNode data = JsonNode.Parse(json);
            JsonObject entities = data["entities"].AsObject();
            JsonObject entity = entities["Q123"].AsObject();
            JsonObject sitelinks = entity["sitelinks"].AsObject();

            Assert.That(sitelinks.Count, Is.EqualTo(3));
            Assert.That(sitelinks["dewiki"]["title"].GetValue<string>(), Is.EqualTo("Test Stadt"));
            Assert.That(sitelinks["frwiki"]["title"].GetValue<string>(), Is.EqualTo("Test Ville"));
        }

        [Test]
        public void GivenSitelinkKey_WhenExtractingLanguageCode_ThenSuffixIsRemoved()
        {
            string[] sitelinkKeys = { "dewiki", "frwiki", "enwiki", "dewikinews", "frwikiquote", "enwikisource", "devoyage" };
            string[] expectedLanguages = { "de", "fr", "en", "de", "fr", "en", "de" };

            for (int i = 0; i < sitelinkKeys.Length; i++)
            {
                string languageCode = System.Text.RegularExpressions.Regex.Replace(
                    sitelinkKeys[i],
                    @"(news|quote|source|voyage|wiki)",
                    "");

                Assert.That(languageCode, Is.EqualTo(expectedLanguages[i]));
            }
        }

        [Test]
        public void GivenJsonWithoutLabels_WhenParsing_ThenEmptyLabels()
        {
            string json = @"{
                ""entities"": {
                    ""Q123"": {
                        ""labels"": {},
                        ""sitelinks"": {}
                    }
                }
            }";

            JsonNode data = JsonNode.Parse(json);
            JsonObject entities = data["entities"].AsObject();
            JsonObject entity = entities["Q123"].AsObject();
            JsonObject labels = entity["labels"].AsObject();

            Assert.That(labels.Count, Is.EqualTo(0));
        }

        [Test]
        public void GivenJsonWithoutEntity_WhenParsing_ThenNullEntity()
        {
            string json = @"{
                ""entities"": {}
            }";

            JsonNode data = JsonNode.Parse(json);
            JsonObject entities = data["entities"].AsObject();

            Assert.That(entities["Q123"], Is.Null);
        }

        [Test]
        public void GivenLabelWithEmptyValue_WhenChecking_ThenIsNullOrWhiteSpaceReturnsTrue()
        {
            Name name = new("");
            Assert.That(Name.IsNullOrWhiteSpace(name), Is.True);

            name = new("   ");
            Assert.That(Name.IsNullOrWhiteSpace(name), Is.True);

            name = null;
            Assert.That(Name.IsNullOrWhiteSpace(name), Is.True);

            name = new("Valid");
            Assert.That(Name.IsNullOrWhiteSpace(name), Is.False);
        }

        [Test]
        public async Task GivenAnEntityWithAnEnglishLabel_WhenGathering_ThenTheDefaultNameIsSet()
        {
            StubWikiData("Q123", BuildEntityJson("Q123", ("en", "Enada")));

            Location location = await wikiDataGatherer.Gather("Q123");

            Assert.That(location.DefaultName, Is.EqualTo("Enada"));
        }

        [Test]
        public async Task GivenAnEntityWithAnEnglishLabel_WhenGathering_ThenTheDefaultNameIsNormalised()
        {
            nameNormaliserMock
                .Setup(x => x.Normalise("en", "Enada"))
                .Returns("Normalised Enada");
            StubWikiData("Q123", BuildEntityJson("Q123", ("en", "Enada")));

            Location location = await wikiDataGatherer.Gather("Q123");

            Assert.That(location.DefaultName, Is.EqualTo("Normalised Enada"));
        }

        [Test]
        public async Task GivenAnEntityWithoutAnEnglishLabel_WhenGathering_ThenTheDefaultNameIsNotSet()
        {
            StubWikiData("Q123", BuildEntityJson("Q123", ("de", "Dezmir")));

            Location location = await wikiDataGatherer.Gather("Q123");

            Assert.That(location.DefaultName, Is.Null);
        }

        [Test]
        public async Task GivenAnEntityWithMultipleLabels_WhenGathering_ThenEveryLabelBecomesAName()
        {
            StubWikiData("Q123", BuildEntityJson("Q123", ("en", "Enada"), ("de", "Dezmir"), ("fr", "Solara")));

            Location location = await wikiDataGatherer.Gather("Q123");

            Assert.That(location.Names.Keys, Is.EquivalentTo(new[] { "en", "de", "fr" }));
            Assert.That(location.Names["en"].OriginalValue, Is.EqualTo("Enada"));
            Assert.That(location.Names["de"].OriginalValue, Is.EqualTo("Dezmir"));
            Assert.That(location.Names["fr"].OriginalValue, Is.EqualTo("Solara"));
        }

        [Test]
        public async Task GivenALabel_WhenGathering_ThenTheValueIsTransliteratedForItsLanguage()
        {
            StubWikiData("Q123", BuildEntityJson("Q123", ("ru", "Измаил")));

            await wikiDataGatherer.Gather("Q123");

            transliterationApiClientMock.Verify(x => x.Transliterate("ru", "Измаил"), Times.Once);
        }

        [Test]
        public async Task GivenALabel_WhenGathering_ThenTheTransliteratedValueIsNormalisedAndUsed()
        {
            transliterationApiClientMock
                .Setup(x => x.Transliterate("ru", "Измаил"))
                .ReturnsAsync("Izmaiil");
            nameNormaliserMock
                .Setup(x => x.Normalise("ru", "Izmaiil"))
                .Returns("Izmail");
            StubWikiData("Q123", BuildEntityJson("Q123", ("ru", "Измаил")));

            Location location = await wikiDataGatherer.Gather("Q123");

            Assert.That(location.Names["ru"].Value, Is.EqualTo("Izmail"));
        }

        [Test]
        public async Task GivenAWhitespaceLabel_WhenGathering_ThenTheLabelIsSkipped()
        {
            StubWikiData("Q123", BuildEntityJson("Q123", ("de", "   "), ("fr", "Solara")));

            Location location = await wikiDataGatherer.Gather("Q123");

            Assert.That(location.Names.ContainsKey("de"), Is.False);
            Assert.That(location.Names.ContainsKey("fr"), Is.True);
        }

        [TestCase("dewiki", "de")]
        [TestCase("frwiki", "fr")]
        [TestCase("dewikinews", "de")]
        [TestCase("frwikiquote", "fr")]
        [TestCase("enwikisource", "en")]
        [TestCase("devoyage", "de")]
        public async Task GivenASitelinkKey_WhenGathering_ThenTheLanguageCodeHasTheSuffixRemoved(string sitelinkKey, string expectedLanguage)
        {
            StubWikiData("Q123", BuildEntityJsonWithSitelinks("Q123", (sitelinkKey, "Newport")));

            Location location = await wikiDataGatherer.Gather("Q123");

            Assert.That(location.Names.ContainsKey(expectedLanguage), Is.True);
        }

        [Test]
        public async Task GivenASitelink_WhenGathering_ThenTheTitleIsTransliteratedAndNormalised()
        {
            transliterationApiClientMock
                .Setup(x => x.Transliterate("de", "Dezmir"))
                .ReturnsAsync("Dezmirel");
            nameNormaliserMock
                .Setup(x => x.Normalise("de", "Dezmirel"))
                .Returns("Dezmirul");
            StubWikiData("Q123", BuildEntityJsonWithSitelinks("Q123", ("dewiki", "Dezmir")));

            Location location = await wikiDataGatherer.Gather("Q123");

            Assert.That(location.Names["de"].Value, Is.EqualTo("Dezmirul"));
        }

        [Test]
        public async Task GivenASitelinkForALanguageAlreadyCoveredByALabel_WhenGathering_ThenTheSitelinkIsIgnored()
        {
            string json = @"{
                ""entities"": {
                    ""Q123"": {
                        ""labels"": {
                            ""de"": { ""value"": ""Dezmir"" }
                        },
                        ""sitelinks"": {
                            ""dewiki"": { ""title"": ""Dezmir Sitelink"" }
                        }
                    }
                }
            }";
            StubWikiData("Q123", json);

            Location location = await wikiDataGatherer.Gather("Q123");

            Assert.That(location.Names["de"].OriginalValue, Is.EqualTo("Dezmir"));
        }

        [Test]
        public async Task GivenASitelinkEqualToTheDefaultName_WhenGathering_ThenTheSitelinkIsRetainedAsASeparateName()
        {
            string json = @"{
                ""entities"": {
                    ""Q123"": {
                        ""labels"": {
                            ""en"": { ""value"": ""Enada"" }
                        },
                        ""sitelinks"": {
                            ""dewiki"": { ""title"": ""Enada"" }
                        }
                    }
                }
            }";
            StubWikiData("Q123", json);

            Location location = await wikiDataGatherer.Gather("Q123");

            Assert.That(location.Names.ContainsKey("de"), Is.True);
        }

        [Test]
        public async Task GivenAnEntityWithoutLabelsOrSitelinks_WhenGathering_ThenTheLocationIsEmpty()
        {
            StubWikiData("Q123", BuildEntityJson("Q123"));

            Location location = await wikiDataGatherer.Gather("Q123");

            Assert.That(location.DefaultName, Is.Null);
            Assert.That(location.Names, Is.Empty);
        }

        [Test]
        public async Task GivenAnIdentifier_WhenGathering_ThenTheIdentifierIsForwardedToTheClient()
        {
            StubWikiData("Q310350", BuildEntityJson("Q310350", ("en", "Enada")));

            await wikiDataGatherer.Gather("Q310350");

            wikiDataClientMock.Verify(x => x.GetEntityJsonAsync("Q310350"), Times.Once);
        }

        [Test]
        public async Task GivenASuccessfulGathering_WhenGathering_ThenAStartedAndSuccessEntryAreLogged()
        {
            StubWikiData("Q123", BuildEntityJson("Q123", ("en", "Enada")));

            await wikiDataGatherer.Gather("Q123");

            Assert.That(
                loggerMock.Invocations.Count(invocation => invocation.Method.Name == nameof(ILogger.Info)),
                Is.EqualTo(2));
        }

        [Test]
        public void GivenAClientFailure_WhenGathering_ThenTheFailureIsLoggedAndRethrown()
        {
            wikiDataClientMock
                .Setup(x => x.GetEntityJsonAsync("Q123"))
                .ThrowsAsync(new System.Net.Http.HttpRequestException("WikiData unavailable"));

            Assert.ThrowsAsync<System.Net.Http.HttpRequestException>(
                async () => await wikiDataGatherer.Gather("Q123"));

            Assert.That(
                loggerMock.Invocations.Count(invocation => invocation.Method.Name == nameof(ILogger.Error)),
                Is.EqualTo(1));
        }

        [Test]
        public async Task GivenALowercaseSitelinkWithRepeatedSuffixes_WhenGathering_ThenTheLanguageCodeIsDerived()
        {
            StubWikiData("Q123", BuildEntityJsonWithSitelinks("Q123", ("dewikinews", "Dezmir")));

            Location location = await wikiDataGatherer.Gather("Q123");

            Assert.That(location.Names["de"].OriginalValue, Is.EqualTo("Dezmir"));
        }

        [Test]
        public async Task GivenMultipleSitelinksForTheSameLanguage_WhenGathering_ThenTheFirstIsRetained()
        {
            StubWikiData("Q123", BuildEntityJsonWithSitelinks("Q123", ("dewiki", "Dezmir"), ("dewikinews", "Other")));

            Location location = await wikiDataGatherer.Gather("Q123");

            Assert.That(location.Names["de"].OriginalValue, Is.EqualTo("Dezmir"));
        }

        private static string BuildEntityJson(string wikiDataId, params (string Language, string Value)[] labels)
        {
            string labelJson = string.Join(
                ",",
                System.Linq.Enumerable.Select(labels, label => $"\"{label.Language}\": {{ \"value\": \"{label.Value}\" }}"));

            return $@"{{
                ""entities"": {{
                    ""{wikiDataId}"": {{
                        ""labels"": {{ {labelJson} }},
                        ""sitelinks"": {{}}
                    }}
                }}
            }}";
        }

        private static string BuildEntityJsonWithSitelinks(string wikiDataId, params (string Key, string Title)[] sitelinks)
        {
            string sitelinkJson = string.Join(
                ",",
                System.Linq.Enumerable.Select(sitelinks, sitelink => $"\"{sitelink.Key}\": {{ \"title\": \"{sitelink.Title}\" }}"));

            return $@"{{
                ""entities"": {{
                    ""{wikiDataId}"": {{
                        ""labels"": {{}},
                        ""sitelinks"": {{ {sitelinkJson} }}
                    }}
                }}
            }}";
        }
        private void StubWikiData(string wikiDataId, string json)
            => wikiDataClientMock
                .Setup(x => x.GetEntityJsonAsync(wikiDataId))
                .ReturnsAsync(json);
    }
}