using System;
using System.Collections.Concurrent;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace ExonymsAPI.IntegrationTests
{
    internal sealed class QueuedCountingHttpMessageHandler : HttpMessageHandler
    {
        private readonly ConcurrentQueue<HttpResponseMessage> responses = new();
        private readonly object syncRoot = new();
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

        public void Enqueue(HttpResponseMessage response)
            => responses.Enqueue(response);

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            lock (syncRoot)
            {
                invocationCount++;
            }

            if (responses.TryDequeue(out HttpResponseMessage response))
            {
                return Task.FromResult(response);
            }

            throw new InvalidOperationException("The queued handler ran out of prepared responses.");
        }
    }
}
