using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace ExonymsAPI.UnitTests.Client.WikiData
{
    internal abstract class RecordingHttpMessageHandler : HttpMessageHandler
    {
        private readonly object syncRoot = new();
        private readonly List<string> receivedEntityTags = [];
        private readonly List<Uri> requestUris = [];
        private int invocationCount;

        public int InvocationCount
        {
            get
            {
                lock (syncRoot)
                {
                    return invocationCount;
                }
            }
        }

        public IReadOnlyList<string> ReceivedEntityTags
        {
            get
            {
                lock (syncRoot)
                {
                    return receivedEntityTags.ToArray();
                }
            }
        }

        public IReadOnlyList<Uri> RequestUris
        {
            get
            {
                lock (syncRoot)
                {
                    return requestUris.ToArray();
                }
            }
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            string entityTag = request.Headers.IfNoneMatch.Count > 0
                ? request.Headers.IfNoneMatch.First().Tag
                : string.Empty;

            lock (syncRoot)
            {
                invocationCount++;
                receivedEntityTags.Add(entityTag);
                requestUris.Add(request.RequestUri!);
            }

            return Task.FromResult(Respond(request));
        }

        protected abstract HttpResponseMessage Respond(HttpRequestMessage request);
    }
}
