using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;

using NuciAPI.Client;
using NuciAPI.Responses;

using ExonymsAPI.Client.TransliterationAPI.Requests;
using ExonymsAPI.Client.TransliterationAPI.Responses;

namespace ExonymsAPI.Client.TransliterationAPI
{
    public sealed class TransliterationApiClient(INuciApiClient nuciApiClient) : ITransliterationApiClient
    {
        private readonly IList<string> languageCodesToTransliterate =
            [
                "ab", // Abkhaz
                "ady", // Adyghe
                "ar", // Arabic
                "ary", // Maghrebi Arabic
                "arz", // Egyptian Arabic
                "ba", // Bashkir
                "be", // Belarussian
                "bg", // Bulgarian
                "bn", // Bengali
                "ber", // Berber
                "cop", // Coptic
                "cu", // Old Church Slavonic
                "cv", // Chuvash
                "el", // Greek
                "grc", // Ancient Greek
                "grc-dor", // Ancient Greek - Doric
                "gy", // Gujarati
                "he", // Hebrew
                "hi", // Hindi
                "hy", // Armenian
                "hyw", // Western Armenian
                "iu", // Inuttitut
                "ja", // Japanese
                "ka", // Georgian
                "kk", // Kazakh
                "kn", // Kannada
                "ko", // Korean
                "ky", // Kyrgyz
                "mk", // Macedonian Slavic
                "ml", // Malayalam
                "mn", // Mongol
                "mr", // Marathi
                "os", // Ossetic
                "ru", // Russian
                "sa", // Sanskrit
                "sh", // SerboCroatian
                "si", // Sinhala
                "sr-ec", // Serbian Cyrillic
                "sr", // Serbian
                "ta", // Tamil
                "te", // Telugu
                "tg-cyrl", // Tajik Cyrillic
                "tg", // Tajik
                "th", // Thai
                "tt-cyrl", // Tatar Cyrillic
                "tt", // Tatar
                "udm", // Udmurt
                "uk", // Ukrainian
                "zh", // Chinese
                "zh-hans", // Simplified Chinese
            ];

        public async Task<string> Transliterate(string languageCode, string name)
        {
            if (!languageCodesToTransliterate.Contains(languageCode))
            {
                return name;
            }

            GetTransliterationsRequest request = new()
            {
                Text = name,
                Language = languageCode
            };

            NuciApiResponse rawResponse = await nuciApiClient.SendRequestAsync<GetTransliterationsRequest, NuciApiContentResponse<TransliterationResponseContent>>(
                HttpMethod.Get,
                request,
                $"transliteration");

            if (!rawResponse.IsSuccessful)
            {
                return name;
            }

            NuciApiContentResponse<TransliterationResponseContent> response = rawResponse as NuciApiContentResponse<TransliterationResponseContent>;

            string transliteratedName = response?.Content?.Text;

            if (string.IsNullOrWhiteSpace(transliteratedName))
            {
                return name;
            }

            return transliteratedName;
        }
    }
}
