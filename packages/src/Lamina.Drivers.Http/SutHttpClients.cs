using System.Net;
using Microsoft.Extensions.Configuration;

namespace Lamina.Drivers.Http;

/// <summary>
/// A spec's <see cref="HttpClient"/>s, one per SUT endpoint registered with
/// <see cref="LaminaBuilderHttpExtensions.AddHttpClient(LaminaBuilder, string)"/>, and one cookie-jar session per user.
/// </summary>
public sealed class SutHttpClients : IDisposable
{
    private readonly SpecScope _scope;
    private readonly ISystemUnderTest _sut;
    private readonly IHttpMessageHandlerFactory _handlers;
    private readonly HashSet<string> _endpoints;
    private readonly double _timeoutMultiplier;
    private readonly Lock _gate = new();
    private readonly Dictionary<(string Endpoint, string User), HttpClient> _sessions = [];

    internal SutHttpClients(SpecScope scope, ISystemUnderTest sut, IHttpMessageHandlerFactory handlers, IEnumerable<HttpEndpoint> endpoints, IConfiguration configuration)
    {
        _scope = scope;
        _sut = sut;
        _handlers = handlers;
        _endpoints = endpoints.Select(e => e.Name).ToHashSet(StringComparer.Ordinal);
        _timeoutMultiplier = TimeoutMultiplier.Read(configuration);
    }

    /// <summary>
    /// Returns a client whose base address is the SUT's URI for <paramref name="endpointName"/>. Every request carries the spec's
    /// test ID as W3C baggage, and the timeout is scaled by <c>Lamina:TimeoutMultiplier</c>.
    /// </summary>
    public HttpClient For(string endpointName)
    {
        RequireRegistered(endpointName);

        // The factory's handler must outlive this client, so the client never disposes the handler chain.
        return Client(endpointName, new SpecBaggageHandler(_scope, user: null, _handlers.CreateHandler(endpointName)), disposeHandler: false);
    }

    /// <summary>
    /// Returns <paramref name="user"/>'s cookie-jar session on <paramref name="endpointName"/>: a client with its own cookie
    /// container that follows redirects, to any origin, the way a browser would. Every request carries
    /// <c>lamina.test=&lt;id&gt;,lamina.user=&lt;user&gt;</c> as W3C baggage, which a pre-arranged sign-in keys on. Asking
    /// again for the same endpoint and user returns the same session, until the spec ends. The session doesn't use handlers
    /// added to the endpoint's <see cref="Microsoft.Extensions.DependencyInjection.IHttpClientBuilder"/>.
    /// </summary>
    public HttpClient Session(string endpointName, string user)
    {
        RequireRegistered(endpointName);
        ArgumentException.ThrowIfNullOrEmpty(user);
        lock (_gate)
        {
            if (!_sessions.TryGetValue((endpointName, user), out var session))
            {
                var cookieJar = new SocketsHttpHandler { CookieContainer = new CookieContainer(), UseCookies = true, AllowAutoRedirect = true };
                session = Client(endpointName, new SpecBaggageHandler(_scope, user, cookieJar), disposeHandler: true);
                _sessions.Add((endpointName, user), session);
            }

            return session;
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            foreach (var session in _sessions.Values)
            {
                session.Dispose();
            }

            _sessions.Clear();
        }
    }

    private HttpClient Client(string endpointName, HttpMessageHandler handler, bool disposeHandler)
    {
        var client = new HttpClient(handler, disposeHandler)
        {
            BaseAddress = _sut.Endpoint(endpointName),
        };
        client.Timeout *= _timeoutMultiplier;
        return client;
    }

    private void RequireRegistered(string endpointName)
    {
        if (!_endpoints.Contains(endpointName))
        {
            throw new InvalidOperationException(
                $"No HTTP client is registered for endpoint '{endpointName}'. Call AddHttpClient(\"{endpointName}\") in the suite's Configure. " +
                $"Registered: {(_endpoints.Count == 0 ? "none" : string.Join(", ", _endpoints.Order(StringComparer.Ordinal)))}.");
        }
    }
}
