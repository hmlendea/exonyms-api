using System;
using System.Net.Http;

namespace ExonymsAPI.UnitTests.Client.WikiData
{
    internal sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : RecordingHttpMessageHandler
    {
        protected override HttpResponseMessage Respond(HttpRequestMessage request)
            => responder(request);
    }
}
