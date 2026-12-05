using System.Net;
using System.Text;
using Microsoft.Extensions.DependencyInjection;

namespace Lamina.Tests;

public sealed class RuntimeCheckTests
{
    private const string Secret = "s3cret";

    [Fact]
    public async Task EachNamedServiceGetsAHeaderProbeAndACookieProbeWithTheSecret()
    {
        var sut = new FakeEchoServices();
        await using var run = await StartAsync(sut, b => b.ExpectRuntime("web-bff", "payments"));

        sut.Probes.Select(p => (p.Url, p.Route, p.Secret)).Order().ShouldBe(
        [
            ("http://payments.test/_lamina/echo", "cookie", Secret),
            ("http://payments.test/_lamina/echo", "header", Secret),
            ("http://web-bff.test/_lamina/echo", "cookie", Secret),
            ("http://web-bff.test/_lamina/echo", "header", Secret),
        ]);
        sut.Probes.ShouldAllBe(p => p.TestId.StartsWith("readiness-", StringComparison.Ordinal));
        sut.Probes.Select(p => p.TestId).Distinct().Count().ShouldBe(4);
    }

    [Fact]
    public async Task TheCheckRunsAfterReadinessAndBeforeRunStartHooks()
    {
        var suite = Suite(new FakeEchoServices(), b => b
            .ExpectRuntime("web-bff")
            .Services.AddSingleton<IRunStartHook>(sp => new RecordingHook(sp.GetRequiredService<List<string>>())));

        await using (await suite.StartAsync(TestContext.Current.CancellationToken))
        {
            suite.Events.ShouldBe(["sut started", "sut ready", "probed web-bff", "probed web-bff", "hook ran"]);
        }
    }

    [Fact]
    public async Task TheStartLineListsTheServicesChecked()
    {
        await using var run = await StartAsync(new FakeEchoServices(), b => b.ExpectRuntime("web-bff").ExpectRuntime("payments", "web-bff"));

        run.StartLine.ShouldEndWith(" Runtime checked: web-bff, payments.");
    }

    [Fact]
    public async Task WithNoServicesNamedTheCheckDoesNotRun()
    {
        var sut = new FakeEchoServices();
        await using var run = await StartAsync(sut, b => b.ExpectRuntime());

        sut.Probes.ShouldBeEmpty();
        run.StartLine.ShouldNotContain("Runtime");
    }

    [Fact]
    public async Task ProbesAreRetriedUntilTheServiceAnswers()
    {
        var sut = new FakeEchoServices { Unreachable = { ["payments"] = 2 } };

        await using var run = await StartAsync(sut, b => b.ExpectRuntime("payments"));

        sut.Unreachable["payments"].ShouldBe(0);
        run.StartLine.ShouldEndWith(" Runtime checked: payments.");
    }

    [Fact]
    public async Task AServiceThatAnswers404FailsTheRunSayingTheRuntimeIsNotEnabledOrMapped()
    {
        var sut = new FakeEchoServices { Status = { ["web-bff"] = HttpStatusCode.NotFound } };

        var error = await Should.ThrowAsync<InvalidOperationException>(() => StartAsync(sut, b => b.ExpectRuntime("web-bff", "payments")));

        error.Message.ShouldBe(
            "The runtime check failed:\n" +
            "- web-bff: GET http://web-bff.test/_lamina/echo answered 404, so the Lamina runtime isn't enabled there or MapLaminaEndpoints isn't called.");
    }

    [Fact]
    public async Task AServiceThatAnswers401FailsTheRunSayingTheSecretIsWrong()
    {
        var sut = new FakeEchoServices { Status = { ["payments"] = HttpStatusCode.Unauthorized } };

        var error = await Should.ThrowAsync<InvalidOperationException>(() => StartAsync(sut, b => b.ExpectRuntime("payments")));

        error.Message.ShouldBe(
            "The runtime check failed:\n" +
            "- payments: GET http://payments.test/_lamina/echo answered 401, so Lamina:Runtime:Secret doesn't match the service's.");
    }

    [Fact]
    public async Task AServiceThatLosesTheTestIdFailsTheRunSayingBaggageWasLost()
    {
        var sut = new FakeEchoServices { LosesHeader = { "web-bff" }, MixesUpCookie = { "payments" } };

        var error = await Should.ThrowAsync<InvalidOperationException>(() => StartAsync(sut, b => b.ExpectRuntime("web-bff", "payments")));

        error.Message.ShouldBe(
            "The runtime check failed:\n" +
            "- web-bff: baggage was lost: the baggage header probe's echo answered testId null, not the ID it sent.\n" +
            "- payments: baggage was lost: the lamina-test cookie probe's echo answered testId \"someone-else\", not the ID it sent.");
    }

    [Fact]
    public async Task AServiceThatNeverAnswersFailsTheRunOnceTheReadyTimeoutRunsOut()
    {
        var sut = new FakeEchoServices { Unreachable = { ["web-bff"] = int.MaxValue } };

        var error = await Should.ThrowAsync<InvalidOperationException>(() => StartAsync(sut, b =>
        {
            b.Configuration["Lamina:Sut:ReadyTimeout"] = "0.3";
            b.ExpectRuntime("web-bff");
        }));

        error.Message.ShouldBe(
            "The runtime check failed:\n" +
            "- web-bff: GET http://web-bff.test/_lamina/echo didn't answer within 00:00:00.3000000: Connection refused (web-bff.test:80).");
    }

    [Fact]
    public async Task AnAttemptTheReadyTimeoutCutsShortDoesNotHideTheFailureBeforeIt()
    {
        var sut = new FakeEchoServices { Unreachable = { ["web-bff"] = 2 }, Hangs = { "web-bff" } };

        var error = await Should.ThrowAsync<InvalidOperationException>(() => StartAsync(sut, b =>
        {
            b.Configuration["Lamina:Sut:ReadyTimeout"] = "0.3";
            b.ExpectRuntime("web-bff");
        }));

        error.Message.ShouldBe(
            "The runtime check failed:\n" +
            "- web-bff: GET http://web-bff.test/_lamina/echo didn't answer within 00:00:00.3000000: Connection refused (web-bff.test:80).");
    }

    [Fact]
    public async Task AFailedCheckDisposesTheSutAndRunsNoHooks()
    {
        var suite = Suite(new FakeEchoServices { Status = { ["web-bff"] = HttpStatusCode.NotFound } }, b => b
            .ExpectRuntime("web-bff")
            .Services.AddSingleton<IRunStartHook>(sp => new RecordingHook(sp.GetRequiredService<List<string>>())));

        await Should.ThrowAsync<InvalidOperationException>(() => suite.StartAsync(TestContext.Current.CancellationToken));

        suite.Events.ShouldNotContain("hook ran");
        suite.Events.ShouldContain("sut disposed");
    }

    [Fact]
    public async Task TheCheckNeedsTheSecret()
    {
        var error = await Should.ThrowAsync<InvalidOperationException>(() => TestSuite.StartAsync(b => b.ExpectRuntime("web-bff")));

        error.Message.ShouldBe("The suite expects the Lamina runtime, but Lamina:Runtime:Secret is not set. Set it to the secret the SUT's services use.");
    }

    [Fact]
    public async Task AServiceTheSutDoesNotHaveFailsTheRunBeforeReadiness()
    {
        var suite = new TestSuite(b =>
        {
            b.Configuration["Lamina:Runtime:Secret"] = Secret;
            b.ExpectRuntime("payments");
        })
        {
            Endpoints = ["web-bff"],
        };

        var error = await Should.ThrowAsync<InvalidOperationException>(() => suite.StartAsync(TestContext.Current.CancellationToken));

        error.Message.ShouldStartWith("The suite needs SUT endpoints that SUT provider 'fake' doesn't have: payments. ");
    }

    private static Task<LaminaRun> StartAsync(FakeEchoServices services, Action<LaminaBuilder> configure) =>
        Suite(services, configure).StartAsync(TestContext.Current.CancellationToken);

    private static TestSuite Suite(FakeEchoServices services, Action<LaminaBuilder> configure) =>
        new(b =>
        {
            b.Configuration["Lamina:Runtime:Secret"] = Secret;
            b.Services.AddKeyedSingleton<HttpMessageHandler>(RuntimeCheck.HttpHandlerKey, (sp, _) => services.WithEvents(sp.GetRequiredService<List<string>>()));
            configure(b);
        });

    private sealed class RecordingHook(List<string> events) : IRunStartHook
    {
        public Task OnRunStartAsync(ISystemUnderTest sut, CancellationToken ct)
        {
            events.Add("hook ran");
            return Task.CompletedTask;
        }
    }

    // Services that run the echo endpoint, each of which can be told to misbehave.
    private sealed class FakeEchoServices : HttpMessageHandler
    {
        private List<string>? _events;

        public List<(string Url, string Route, string? Secret, string TestId)> Probes { get; } = [];

        public Dictionary<string, HttpStatusCode> Status { get; } = new(StringComparer.Ordinal);

        public Dictionary<string, int> Unreachable { get; } = new(StringComparer.Ordinal);

        public HashSet<string> Hangs { get; } = new(StringComparer.Ordinal);

        public HashSet<string> LosesHeader { get; } = new(StringComparer.Ordinal);

        public HashSet<string> MixesUpCookie { get; } = new(StringComparer.Ordinal);

        public FakeEchoServices WithEvents(List<string> events)
        {
            _events = events;
            return this;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var service = request.RequestUri!.Host.Replace(".test", string.Empty, StringComparison.Ordinal);
            lock (Unreachable)
            {
                if (Unreachable.TryGetValue(service, out var left) && left > 0)
                {
                    Unreachable[service] = left - 1;
                    throw new HttpRequestException($"Connection refused ({request.RequestUri.Host}:80)");
                }
            }

            if (Hangs.Contains(service))
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            var baggage = request.Headers.TryGetValues("baggage", out var values) ? LaminaBaggage.TestId(values) : null;
            var cookie = request.Headers.TryGetValues("Cookie", out var cookies) ? cookies.Single().Split('=')[1] : null;
            var route = baggage is null ? "cookie" : "header";
            var sent = baggage ?? cookie ?? throw new InvalidOperationException("A probe with no test ID.");
            var secret = request.Headers.TryGetValues("Lamina-Secret", out var secrets) ? secrets.Single() : null;
            lock (Probes)
            {
                Probes.Add((request.RequestUri.ToString(), route, secret, sent));
                _events?.Add($"probed {service}");
            }

            if (Status.TryGetValue(service, out var status))
            {
                return new HttpResponseMessage(status);
            }

            var echoed = (route, service) switch
            {
                ("header", _) when LosesHeader.Contains(service) => "null",
                ("cookie", _) when MixesUpCookie.Contains(service) => "\"someone-else\"",
                _ => $"\"{sent}\"",
            };
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent($$"""{"service":"{{service}}","testId":{{echoed}}}""", Encoding.UTF8, "application/json"),
            };
        }
    }
}
