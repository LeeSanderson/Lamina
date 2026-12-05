using System.Net;

namespace Lamina.Aspire.IntegrationTests;

public sealed class SutAspireTests : IDisposable
{
    private readonly HttpClient _http = new();

    [Fact]
    public async Task StartsTheAppHostWithTheGivenArgumentsAndServesEachResourceOnItsHttpEndpoint()
    {
        await using var run = await new AspireSuite("--Greeting", "bonjour").StartAsync(TestContext.Current.CancellationToken);

        var greeting = await _http.GetStringAsync(run.Sut.Endpoint("greeter"), TestContext.Current.CancellationToken);

        greeting.ShouldBe("bonjour");
    }

    [Fact]
    public async Task TheRunStartsOnlyOnceEveryResourceIsHealthy()
    {
        await using var run = await new AspireSuite("--LateBy", "00:00:04").StartAsync(TestContext.Current.CancellationToken);

        using var health = await _http.GetAsync(new Uri(run.Sut.Endpoint("late"), "health"), TestContext.Current.CancellationToken);

        health.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task DisposingTheRunStopsTheAppHost()
    {
        var run = await new AspireSuite().StartAsync(TestContext.Current.CancellationToken);
        var greeter = run.Sut.Endpoint("greeter");

        await run.DisposeAsync();

        await Should.ThrowAsync<HttpRequestException>(() => _http.GetStringAsync(greeter, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AnEndpointThatIsNotAResourceFailsListingTheResources()
    {
        await using var run = await new AspireSuite().StartAsync(TestContext.Current.CancellationToken);

        var error = Should.Throw<ArgumentException>(() => run.Sut.Endpoint("greeterr"));

        error.Message.ShouldStartWith("The AppHost has no resource named 'greeterr'. Resources: payment-provider, greeter, late.");
    }

    [Fact]
    public async Task ResolvesEachConnectionStringResourceWhileTheRunStarts()
    {
        await using var run = await new AspireSuite("--ConnectionStrings:ledger", "Host=ledger.test;Database=ledger").StartAsync(TestContext.Current.CancellationToken);

        run.Sut.ConnectionStringNames.ShouldBe(["ledger"]);
        run.Sut.ConnectionString("ledger").ShouldBe("Host=ledger.test;Database=ledger");
    }

    [Fact]
    public async Task AConnectionStringThatIsNotAResourceFailsListingTheKnownOnes()
    {
        await using var run = await new AspireSuite().StartAsync(TestContext.Current.CancellationToken);

        var error = Should.Throw<ArgumentException>(() => run.Sut.ConnectionString("kafka"));

        error.Message.ShouldStartWith("The AppHost has no connection string named 'kafka'. Known: ledger.");
    }

    [Fact]
    public async Task MetadataNamesTheProviderTheAppHostAndItsArguments()
    {
        await using var run = await new AspireSuite("--Greeting", "hi").StartAsync(TestContext.Current.CancellationToken);

        run.Sut.Metadata.ShouldBe(
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["provider"] = "aspire",
                ["apphost"] = "Lamina.IntegrationTests.AppHost",
                ["arguments"] = "--Greeting hi",
                ["resources"] = "payment-provider, greeter, late",
            },
            ignoreOrder: true);
    }

    [Fact]
    public async Task TheStartLineGivesTheProviderAndEachResourceWithItsUrl()
    {
        var run = await new AspireSuite().StartAsync(TestContext.Current.CancellationToken);
        var endpoints = $"payment-provider = {run.Sut.Endpoint("payment-provider")}, greeter = {run.Sut.Endpoint("greeter")}, late = {run.Sut.Endpoint("late")}";
        await run.DisposeAsync();

        run.StartLine.ShouldStartWith("Lamina run started with SUT provider 'aspire', ready in ");
        run.StartLine.ShouldContain($"Endpoints: {endpoints}. Metadata: provider = aspire, apphost = Lamina.IntegrationTests.AppHost");
        run.TeardownLine.ShouldNotBeNull().ShouldMatch(@"^Lamina run torn down in \d+\.\d s\.$");
    }

    [Fact]
    public async Task AResourceThatNeverBecomesHealthyFailsTheRunNamingItsStateAndLogs()
    {
        var settings = Directory.CreateTempSubdirectory("lamina-aspire-");
        try
        {
            await File.WriteAllTextAsync(Path.Combine(settings.FullName, "appsettings.json"), """{ "Lamina": { "Sut": { "ReadyTimeout": "15" } } }""", TestContext.Current.CancellationToken);
            var suite = new AspireSuite("--LateBy", "1.00:00:00") { Settings = settings.FullName };

            var error = await Should.ThrowAsync<TimeoutException>(() => suite.StartAsync(TestContext.Current.CancellationToken));

            error.Message.ShouldStartWith("The Aspire AppHost was not ready within 00:00:15. Resources not healthy:");
            error.Message.ShouldContain("- late: state Running, health Unhealthy");
            error.Message.ShouldNotContain("- greeter:");
            error.Message.ShouldContain("Now listening on");
        }
        finally
        {
            settings.Delete(recursive: true);
        }
    }

    public void Dispose() => _http.Dispose();
}
