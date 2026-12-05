namespace Lamina.Drivers.Playwright.Tests;

public sealed class SessionTests
{
    [Fact]
    public async Task EachActorGetsItsOwnContextAndAllStayOpenUntilTheScopeEnds()
    {
        var browser = new FakeBrowser();
        await using var run = await PlaywrightSuite.StartAsync(browser);
        var scope = run.CreateScope(channel: null, specName: "spec");
        var sessions = scope.Services.GetRequiredService<BrowserSessions>();

        var alice = await sessions.OpenAsync("web-bff", "alice");
        var bob = await sessions.OpenAsync("web-bff", "bob");

        browser.Contexts.Select(c => c.Page).ShouldBe([alice, bob]);
        await browser.Contexts[0].Context.DidNotReceive().CloseAsync(Arg.Any<BrowserContextCloseOptions>());

        await scope.DisposeAsync();

        await browser.Contexts[0].Context.Received(1).CloseAsync(Arg.Any<BrowserContextCloseOptions>());
        await browser.Contexts[1].Context.Received(1).CloseAsync(Arg.Any<BrowserContextCloseOptions>());
    }

    [Fact]
    public async Task OpeningASecondSessionForTheSameActorIsRefused()
    {
        var browser = new FakeBrowser();
        await using var run = await PlaywrightSuite.StartAsync(browser);
        await using var scope = run.CreateScope(channel: null, specName: "spec");
        var sessions = scope.Services.GetRequiredService<BrowserSessions>();
        await sessions.OpenAsync("web-bff", "alice");

        var failure = await Should.ThrowAsync<InvalidOperationException>(() => sessions.OpenAsync("web-bff", "alice"));

        failure.Message.ShouldBe("'alice' already has a browser session in this spec. Use the page OpenAsync returned for them.");
        browser.Contexts.Count.ShouldBe(1);
    }

    [Fact]
    public async Task TheContextsBaseUrlIsTheEndpoint()
    {
        var browser = new FakeBrowser();
        await using var run = await PlaywrightSuite.StartAsync(browser);
        await using var scope = run.CreateScope(channel: null, specName: "spec");

        await scope.Services.GetRequiredService<BrowserSessions>().OpenAsync("web-bff", "alice");

        browser.Contexts.ShouldHaveSingleItem().Options.BaseURL.ShouldBe("http://web-bff.test:8080/");
    }

    [Fact]
    public async Task EveryRequestCarriesTheTestIdAndTheActorAsBaggage()
    {
        var browser = new FakeBrowser();
        await using var run = await PlaywrightSuite.StartAsync(browser);
        await using var scope = run.CreateScope(channel: null, specName: "spec");

        await scope.Services.GetRequiredService<BrowserSessions>().OpenAsync("web-bff", "alice");

        browser.Contexts.ShouldHaveSingleItem().Options.ExtraHTTPHeaders.ShouldBe(
            [new("baggage", $"lamina.test={scope.TestId},lamina.user=alice")]);
    }

    [Fact]
    public async Task TheTestIdCookieIsSetOnTheEndpointsOriginBeforeThePageOpens()
    {
        var browser = new FakeBrowser();
        await using var run = await PlaywrightSuite.StartAsync(browser);
        await using var scope = run.CreateScope(channel: null, specName: "spec");

        await scope.Services.GetRequiredService<BrowserSessions>().OpenAsync("web-bff", "alice");

        var context = browser.Contexts.ShouldHaveSingleItem().Context;
        Received.InOrder(async () =>
        {
            await context.AddCookiesAsync(Arg.Is<IEnumerable<Cookie>>(cookies => IsTestIdCookie(cookies.Single(), scope.TestId)));
            await context.NewPageAsync();
        });
    }

    [Fact]
    public async Task TracingStartsWithScreenshotsSnapshotsAndSources()
    {
        var browser = new FakeBrowser();
        await using var run = await PlaywrightSuite.StartAsync(browser);
        await using var scope = run.CreateScope(channel: null, specName: "spec");

        await scope.Services.GetRequiredService<BrowserSessions>().OpenAsync("web-bff", "alice");

        await browser.Contexts.ShouldHaveSingleItem().Tracing.Received(1).StartAsync(
            Arg.Is<TracingStartOptions>(o => o.Screenshots == true && o.Snapshots == true && o.Sources == true));
    }

    [Theory]
    [InlineData(null, 30_000)]
    [InlineData("2.5", 75_000)]
    public async Task PlaywrightsDefaultTimeoutsAreScaledByTheTimeoutMultiplier(string? multiplier, float expected)
    {
        var browser = new FakeBrowser();
        await using var run = await PlaywrightSuite.StartAsync(browser, lamina => lamina.Configuration["Lamina:TimeoutMultiplier"] = multiplier);
        await using var scope = run.CreateScope(channel: null, specName: "spec");

        await scope.Services.GetRequiredService<BrowserSessions>().OpenAsync("web-bff", "alice");

        var context = browser.Contexts.ShouldHaveSingleItem().Context;
        context.Received(1).SetDefaultTimeout(expected);
        context.Received(1).SetDefaultNavigationTimeout(expected);
    }

    private static bool IsTestIdCookie(Cookie cookie, string testId) =>
        cookie is { Name: "lamina-test", Url: "http://web-bff.test:8080" } && cookie.Value == testId;
}
