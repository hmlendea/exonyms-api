using System.Net.Http;
using System.Threading.Tasks;

namespace ExonymsAPI.Client.WikiData
{
    /// <summary>
    /// Sends outbound requests to the WikiData API through a shared, throttled transport.
    /// </summary>
    public interface IWikiDataClient
    {
        /// <summary>
        /// Sends a GET request to the specified WikiData URI, respecting the configured outbound rate.
        /// </summary>
        /// <param name="requestUri">The absolute WikiData request URI.</param>
        /// <returns>The HTTP response message.</returns>
        Task<HttpResponseMessage> SendAsync(string requestUri);
    }
}
