using System;

namespace ExonymsAPI.Client.WikiData
{
    /// <summary>
    /// Represents a cached WikiData entity document.
    /// </summary>
    public sealed class WikiDataEntityCacheEntry
    {
        /// <summary>
        /// Gets or sets the entity document JSON.
        /// </summary>
        public string Json { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the entity tag returned by WikiData.
        /// </summary>
        public string EntityTag { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the time when the entity was stored.
        /// </summary>
        public DateTime StoredAt { get; set; }
    }
}
