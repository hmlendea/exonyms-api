using System;

namespace ExonymsAPI.Client.WikiData
{
    internal sealed class WikiDataEntityCacheEntry
    {
        public string Json { get; set; } = string.Empty;

        public string EntityTag { get; set; } = string.Empty;

        public DateTime StoredAt { get; set; }
    }
}
