using System;
using System.Collections.Concurrent;
using System.Net.Http;

namespace ExonymsAPI.UnitTests.Client.WikiData
{
    internal sealed class SequencedHttpMessageHandler(params HttpResponseMessage[] responses) : RecordingHttpMessageHandler
    {
        private readonly ConcurrentQueue<HttpResponseMessage> responses = new(responses);

        protected override HttpResponseMessage Respond(HttpRequestMessage request)
        {
            if (responses.TryDequeue(out HttpResponseMessage response))
            {
                return response;
            }

            throw new InvalidOperationException("The sequenced handler ran out of prepared responses.");
        }
    }
}
