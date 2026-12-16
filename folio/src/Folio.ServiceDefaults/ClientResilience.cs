using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;

namespace Folio.ServiceDefaults;

public static class ClientResilience
{
    private const int CircuitBreakerSamplingAttempts = 2;

    public static IHttpClientBuilder WithoutResilience(this IHttpClientBuilder client)
    {
#pragma warning disable EXTEXP0001
        client.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001
        return client;
    }

    public static IHttpClientBuilder WithoutCuttingAttemptsShort(this IHttpClientBuilder client) =>
        client.WithWholeRequestAttempts(retryUnsafeRequests: true);

    // For a client whose unsafe requests mustn't be sent twice at all.
    public static IHttpClientBuilder WithoutRetryingUnsafeRequests(this IHttpClientBuilder client) =>
        client.WithWholeRequestAttempts(retryUnsafeRequests: false);

    private static IHttpClientBuilder WithWholeRequestAttempts(this IHttpClientBuilder client, bool retryUnsafeRequests)
    {
        client.WithoutResilience().AddStandardResilienceHandler(options =>
        {
            if (!retryUnsafeRequests)
            {
                options.Retry.DisableForUnsafeHttpMethods();
            }

            options.AttemptTimeout.Timeout = options.TotalRequestTimeout.Timeout;
            options.CircuitBreaker.SamplingDuration = options.AttemptTimeout.Timeout * CircuitBreakerSamplingAttempts;
        });
        return client;
    }
}
