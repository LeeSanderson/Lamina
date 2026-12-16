using System.Diagnostics;

namespace Lamina.Drivers.Http;

internal sealed class SpecBaggageHandler(SpecScope scope, string? user, HttpMessageHandler inner) : DelegatingHandler(inner)
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var activity = new Activity("Lamina.Spec").SetBaggage(LaminaBaggage.TestIdKey, scope.TestId);
        if (user is not null)
        {
            activity.SetBaggage(LaminaBaggage.UserKey, user);
        }

        activity.Start();
        return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
    }
}
