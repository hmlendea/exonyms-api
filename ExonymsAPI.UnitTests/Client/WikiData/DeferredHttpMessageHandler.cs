using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace ExonymsAPI.UnitTests.Client.WikiData
{
    internal sealed class DeferredHttpMessageHandler(Func<HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        private readonly TaskCompletionSource releaseGate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int invocationCount;

        public int InvocationCount => Volatile.Read(ref invocationCount);

        public void Release()
            => releaseGate.TrySetResult();

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref invocationCount);

            await releaseGate.Task;

            return responseFactory();
        }
    }
}
