using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Lamina;

// The opt-in run-start probe that proves the test context reaches each named SUT service (LaminaBuilder.ExpectRuntime): a
// baggage header probe and a lamina-test cookie probe to each service's echo endpoint, retried until they answer.
internal sealed class RuntimeCheck
{
    // Tests swap the network for fake services by registering a handler under this key.
    internal const string HttpHandlerKey = "Lamina.RuntimeCheck";

    private const string EchoPath = "_lamina/echo";
    private const double BackOffFactor = 1.5;
    private static readonly TimeSpan FirstDelay = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan MaxDelay = TimeSpan.FromMilliseconds(500);

    private readonly List<string> _services = [];

    internal IReadOnlyList<string> Services => _services;

    internal void Add(IEnumerable<string> services)
    {
        foreach (var service in services)
        {
            ArgumentException.ThrowIfNullOrEmpty(service);
            if (!_services.Contains(service, StringComparer.Ordinal))
            {
                _services.Add(service);
            }
        }
    }

    internal string? Secret(IConfiguration configuration)
    {
        if (_services.Count == 0)
        {
            return null;
        }

        return configuration[LaminaRuntimeContract.SecretSetting] is { Length: > 0 } secret
            ? secret
            : throw new InvalidOperationException(
                $"The suite expects the Lamina runtime, but {LaminaRuntimeContract.SecretSetting} is not set. Set it to the secret the SUT's services use.");
    }

    internal async Task RunAsync(ISystemUnderTest system, IServiceProvider services, string secret, TimeSpan timeout, CancellationToken ct)
    {
        var handler = services.GetKeyedService<HttpMessageHandler>(HttpHandlerKey);
        using var http = handler is null
            ? new HttpClient(new SocketsHttpHandler { UseCookies = false }, disposeHandler: true)
            : new HttpClient(handler, disposeHandler: false);
        var probe = new Prober(http, secret, TimeProvider.System, timeout);

        var failures = await Task.WhenAll(_services.Select(service => CheckAsync(system, service, probe, ct))).ConfigureAwait(false);
        var lines = failures.OfType<string>().ToList();
        if (lines.Count > 0)
        {
            throw new InvalidOperationException($"The runtime check failed:\n{string.Join('\n', lines.Select(line => $"- {line}"))}");
        }
    }

    private static async Task<string?> CheckAsync(ISystemUnderTest system, string service, Prober probe, CancellationToken ct)
    {
        var echo = new Uri(system.Endpoint(service), EchoPath);
        var outcomes = await Task.WhenAll(probe.UntilAnsweredAsync(echo, Route.Header, ct), probe.UntilAnsweredAsync(echo, Route.Cookie, ct))
            .ConfigureAwait(false);
        return FailureMessageOrNull(service, echo, probe.Timeout, outcomes);
    }

    private static string? FailureMessageOrNull(string service, Uri echo, TimeSpan timeout, ProbeOutcome[] outcomes)
    {
        if (Array.Exists(outcomes, o => o.Status == HttpStatusCode.NotFound))
        {
            return $"{service}: GET {echo} answered 404, so the Lamina runtime isn't enabled there or MapLaminaEndpoints isn't called.";
        }

        if (Array.Exists(outcomes, o => o.Status == HttpStatusCode.Unauthorized))
        {
            return $"{service}: GET {echo} answered 401, so {LaminaRuntimeContract.SecretSetting} doesn't match the service's.";
        }

        if (Array.Find(outcomes, o => o.Status is null) is { } unanswered)
        {
            return $"{service}: GET {echo} didn't answer within {timeout.ToString("c", CultureInfo.InvariantCulture)}: {EndingWithAFullStop(unanswered.Problem)}";
        }

        if (Array.Find(outcomes, o => o.Problem is not null) is { } unexpected)
        {
            return $"{service}: GET {echo} {unexpected.Problem}";
        }

        var lost = outcomes.Where(o => !string.Equals(o.Echoed, o.Sent, StringComparison.Ordinal)).ToList();
        if (lost.Count == 0)
        {
            return null;
        }

        var whose = lost.Count == 1 ? "ID it" : "IDs they";
        return $"{service}: baggage was lost: {string.Join(" and ", lost.Select(o => $"{Describe(o.Route)}'s echo answered testId {Quoted(o.Echoed)}"))}, " +
            $"not the {whose} sent.";
    }

    private static string EndingWithAFullStop(string? text) => text is null || text.EndsWith('.') ? text ?? string.Empty : $"{text}.";

    private static string Describe(Route route) => route == Route.Header ? "the baggage header probe" : "the lamina-test cookie probe";

    private static string Quoted(string? testId) => testId is null ? "null" : JsonSerializer.Serialize(testId);

    private enum Route
    {
        Header,
        Cookie,
    }

    // Status is null when the service never answered; Problem says what was wrong with an answer that wasn't an echo.
    private sealed record ProbeOutcome(Route Route, string Sent, HttpStatusCode? Status, string? Echoed, string? Problem)
    {
        internal const string StillWaiting = "the request was still waiting when the time ran out.";

        internal bool CutShort => Status is null && string.Equals(Problem, StillWaiting, StringComparison.Ordinal);
    }

    private sealed class Prober(HttpClient http, string secret, TimeProvider clock, TimeSpan timeout)
    {
        internal TimeSpan Timeout => timeout;

        internal async Task<ProbeOutcome> UntilAnsweredAsync(Uri echo, Route route, CancellationToken ct)
        {
            var started = clock.GetTimestamp();
            var delay = FirstDelay;
            var outcome = await ProbeAsync(echo, route, timeout, ct).ConfigureAwait(false);
            while (!IsAnswer(outcome))
            {
                var left = timeout - clock.GetElapsedTime(started);
                if (left <= TimeSpan.Zero)
                {
                    return outcome;
                }

                await Task.Delay(delay < left ? delay : left, clock, ct).ConfigureAwait(false);
                delay *= BackOffFactor;
                if (delay > MaxDelay)
                {
                    delay = MaxDelay;
                }

                left = timeout - clock.GetElapsedTime(started);
                if (left <= TimeSpan.Zero)
                {
                    return outcome;
                }

                outcome = Latest(outcome, await ProbeAsync(echo, route, left, ct).ConfigureAwait(false));
            }

            return outcome;
        }

        // An attempt the deadline cut short says less than the failure before it, such as a refused connection.
        private static ProbeOutcome Latest(ProbeOutcome previous, ProbeOutcome next) =>
            next.CutShort && previous.Status is null && !previous.CutShort ? previous : next;

        // A service that isn't listening yet, or is failing on its way up, is asked again; any other answer settles it.
        private static bool IsAnswer(ProbeOutcome outcome) => outcome.Status is { } status && status < HttpStatusCode.InternalServerError;

        private async Task<ProbeOutcome> ProbeAsync(Uri echo, Route route, TimeSpan left, CancellationToken ct)
        {
            var testId = $"readiness-{Guid.NewGuid():N}";
            using var request = new HttpRequestMessage(HttpMethod.Get, echo);
            request.Headers.Add(LaminaRuntimeContract.SecretHeader, secret);
            if (route == Route.Header)
            {
                request.Headers.Add("baggage", $"{LaminaBaggage.TestIdKey}={testId}");
            }
            else
            {
                request.Headers.Add("Cookie", $"{LaminaRuntimeContract.TestIdCookie}={testId}");
            }

            using var attempt = CancellationTokenSource.CreateLinkedTokenSource(ct);
            attempt.CancelAfter(left > TimeSpan.Zero ? left : TimeSpan.Zero);
            try
            {
                using var response = await http.SendAsync(request, attempt.Token).ConfigureAwait(false);
                if (response.StatusCode != HttpStatusCode.OK)
                {
                    var problem = $"answered {response.StatusCode:D} ({response.ReasonPhrase}).";
                    return new ProbeOutcome(route, testId, response.StatusCode, Echoed: null, problem);
                }

                var body = await response.Content.ReadAsStringAsync(attempt.Token).ConfigureAwait(false);
                return EchoedTestId(body) is (true, var echoed)
                    ? new ProbeOutcome(route, testId, response.StatusCode, echoed, Problem: null)
                    : new ProbeOutcome(route, testId, response.StatusCode, Echoed: null, $"answered 200 but not with an echo: {body}");
            }
            catch (HttpRequestException error)
            {
                return new ProbeOutcome(route, testId, Status: null, Echoed: null, error.Message);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                return new ProbeOutcome(route, testId, Status: null, Echoed: null, ProbeOutcome.StillWaiting);
            }
        }

        private static (bool IsEcho, string? TestId) EchoedTestId(string body)
        {
            try
            {
                using var json = JsonDocument.Parse(body);
                if (json.RootElement.ValueKind != JsonValueKind.Object || !json.RootElement.TryGetProperty("testId", out var testId))
                {
                    return (false, null);
                }

                return (true, testId.ValueKind == JsonValueKind.String ? testId.GetString() : null);
            }
            catch (JsonException)
            {
                return (false, null);
            }
        }
    }
}
