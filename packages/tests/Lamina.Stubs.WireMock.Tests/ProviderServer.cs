using System.Net;
using System.Net.Http.Json;
using WireMock.Server;
using WireMock.Settings;

namespace Lamina.Stubs.WireMock.Tests;

// An in-process WireMock.Net server, and the test's own view of it: what the SUT would send, and what mappings exist.
public sealed class ProviderServer : IAsyncDisposable
{
    // Bound to loopback only. WireMock's default listens on every interface (http://*:port),
    // which makes the Windows firewall prompt for each new test executable path. Port 0 lets Kestrel pick a free port
    // as it binds; a port probed beforehand can be taken by a parallel test before WireMock binds it.
    private readonly WireMockServer _server = WireMockServer.Start(new WireMockServerSettings
    {
        Urls = ["http://127.0.0.1:0"],
        StartAdminInterface = true,
    });

    private readonly HttpClient _http = new();

    public Uri Url => new(_server.Url!);

    public IReadOnlyList<Guid> MappingIds => [.. _server.Mappings.Where(m => !m.IsAdminInterface).Select(m => m.Guid)];

    public int JournalCount => _server.LogEntries.Count;

    public Task<LaminaRun> StartRunAsync() =>
        new WireMockSuite(Url).StartAsync(TestContext.Current.CancellationToken);

    public IReadOnlyList<string> ScenarioNames => [.. _server.Scenarios.Select(s => s.Name)];

    public async Task<HttpStatusCode> CreatePaymentAsync(string card) =>
        (await CreatePaymentAnsweredAsync(card)).Status;

    public async Task<(HttpStatusCode Status, string Body)> CreatePaymentAnsweredAsync(string card)
    {
        using var response = await _http.PostAsJsonAsync(
            new Uri(Url, "payments"),
            new { amount = 999, currency = "GBP", cardToken = card, reference = $"order-{card}" },
            TestContext.Current.CancellationToken);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    public async Task<HttpStatusCode> CreatePaymentForPayerAsync(string email)
    {
        using var response = await _http.PostAsJsonAsync(
            new Uri(Url, "payments"),
            new { amount = 999, currency = "GBP", cardToken = "visa", payer = new { email, name = "A Payer" } },
            TestContext.Current.CancellationToken);
        return response.StatusCode;
    }

    // Sends any request, as the SUT would, optionally carrying a W3C baggage header. WireMock journals it whether or not a rule matches.
    public async Task SendAsync(HttpMethod method, string pathAndQuery, object? body, string? baggage)
    {
        using var request = new HttpRequestMessage(method, new Uri(Url, pathAndQuery));
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        if (baggage is not null)
        {
            request.Headers.Add("baggage", baggage);
        }

        using var response = await _http.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public async Task<HttpStatusCode> CreatePaymentWithinAsync(string card, TimeSpan timeout)
    {
        using var http = new HttpClient { Timeout = timeout };
        using var response = await http.PostAsJsonAsync(
            new Uri(Url, "payments"),
            new { amount = 999, currency = "GBP", cardToken = card, reference = $"order-{card}" },
            TestContext.Current.CancellationToken);
        return response.StatusCode;
    }

    public ValueTask DisposeAsync()
    {
        _http.Dispose();
        _server.Stop();
        _server.Dispose();
        return ValueTask.CompletedTask;
    }

    private sealed class WireMockSuite(Uri provider) : LaminaSuite
    {
        protected override void Configure(LaminaBuilder builder) =>
            builder
                .UseSut(sut => sut.AddProvider("stubbed", _ => new StubbedSut(provider)))
                .AddChannel("api", isDefault: true)
                .AddStub<PaymentProviderStub>();
    }
}
