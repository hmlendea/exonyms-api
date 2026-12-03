using System.Text.Json.Serialization;

namespace ExonymsAPI.Client.WikiData
{
    internal sealed class WikiDataFileCacheDocument
    {
        [JsonPropertyName("json")]
        public string Json { get; set; } = string.Empty;

        [JsonPropertyName("entityTag")]
        public string EntityTag { get; set; } = string.Empty;

        [JsonPropertyName("storedAt")]
        public string StoredAt { get; set; } = string.Empty;

        [JsonPropertyName("rateLimitedUntil")]
        public string? RateLimitedUntil { get; set; }
    }
}
