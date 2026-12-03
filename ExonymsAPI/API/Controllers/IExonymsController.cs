using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc;

using ExonymsAPI.API.Requests;

namespace ExonymsAPI.API.Controllers
{
    /// <summary>
    /// Serves exonym gathering requests.
    /// </summary>
    public interface IExonymsController
    {
        /// <summary>
        /// Gathers exonyms for the requested location identifiers.
        /// </summary>
        /// <param name="request">The exonym gathering request.</param>
        /// <returns>The response carrying the gathered exonyms.</returns>
        Task<ActionResult> Get(GetExonymsRequest request);
    }
}