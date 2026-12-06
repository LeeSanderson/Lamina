using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;

namespace Folio.ServiceDefaults;

// AddServiceDefaults gives every HttpClient the standard resilience handler. These replace it for clients it doesn't suit.
public static class ClientResilience
{
    // The circuit breaker requires a sampling duration of at least twice the attempt timeout.
    private const int CircuitBreakerSamplingAttempts = 2;

    // For a client whose caller owns every retry: the standard handler would retry inside each call and hide the answers
    // the caller's own loop acts on.
    public static IHttpClientBuilder WithoutResilience(this IHttpClientBuilder client)
    {
#pragma warning disable EXTEXP0001 // RemoveAllResilienceHandlers is experimental; it is the only way to opt one client out of ConfigureHttpClientDefaults.
        client.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001
        return client;
    }

    // For a client whose unsafe requests are idempotent: they may be retried once an attempt has failed, but an attempt
    // may take the whole request's time, since cutting it short and sending it again would race the first.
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
