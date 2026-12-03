namespace ExonymsAPI.Configuration
{
    public sealed class WikiDataSettings
    {
        public static string SectionName => "wikiDataSettings";

        public int MaxRetries { get; set; } = 3;

        public double MaxRetryDelaySeconds { get; set; } = 60;

        public double NegativeCacheDurationSeconds { get; set; } = 60;

        public string? CacheDirectory { get; set; }

        public double RequestsPerSecond { get; set; } = 1;

        public int CacheDurationSeconds { get; set; } = 86400;
    }
}
