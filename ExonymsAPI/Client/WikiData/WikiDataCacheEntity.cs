using System;

using NuciDAL.DataObjects;

namespace ExonymsAPI.Client.WikiData
{
    /// <summary>
    /// Represents a persisted WikiData cache entry for a single entity identifier.
    /// </summary>
    public sealed class WikiDataCacheEntity : EntityBase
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

        /// <summary>
        /// Gets or sets the time until which the entity is suppressed after a rate limit.
        /// </summary>
        public DateTime? RateLimitedUntil { get; set; }
    }
}