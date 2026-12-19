using Microsoft.Extensions.DependencyInjection;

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

    public static IHttpClientBuilder WithoutCuttingAttemptsShort(this IHttpClientBuilder client)
    {
        client.WithoutResilience().AddStandardResilienceHandler(options =>
        {
            options.AttemptTimeout.Timeout = options.TotalRequestTimeout.Timeout;
            options.CircuitBreaker.SamplingDuration = options.AttemptTimeout.Timeout * CircuitBreakerSamplingAttempts;
        });
        return client;
    }
}
