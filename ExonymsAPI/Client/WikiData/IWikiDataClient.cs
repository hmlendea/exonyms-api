using System.Net.Http;
using System.Threading.Tasks;

namespace ExonymsAPI.Client.WikiData
{
    /// <summary>
    /// Sends outbound requests to the WikiData API through a shared, throttled, cached transport.
    /// </summary>
    public interface IWikiDataClient
    {
        /// <summary>
        /// Retrieves the raw JSON entity document for the specified WikiData identifier.
        /// Responses are cached in memory and revalidated with the origin using the stored
        /// entity tag, so unchanged entities are served from cache without a body transfer.
        /// </summary>
        /// <param name="wikiDataId">The WikiData entity identifier, for example <c>Q42</c>.</param>
        /// <returns>The entity document JSON.</returns>
        Task<string> GetEntityJsonAsync(string wikiDataId);
    }
}
