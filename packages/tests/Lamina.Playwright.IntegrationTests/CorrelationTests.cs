using static Microsoft.Playwright.Assertions;

namespace Lamina.Playwright.IntegrationTests;

[Collection(typeof(BrowserCollection))]
public sealed class CorrelationTests
{
    [Fact]
    public async Task TheBaggageHeaderReachesNavigationFetchAndTheWebSocketHandshake()
    {
        var (run, sut) = await PlaywrightSuite.StartAsync();
        await using var _ = run;
        await using var scope = run.CreateScope(channel: null, specName: "spec");
        var page = await scope.Services.GetRequiredService<BrowserSessions>().OpenAsync("web", "alice");

        await page.GotoAsync("");
        await Expect(page.GetByTestId("status")).ToHaveTextAsync("done");

        var seen = sut.SeenBy(scope.TestId);
        seen.Select(request => request.Path).ShouldBe(["/", "/echo", "/ws"], ignoreOrder: true);
        seen.ShouldAllBe(request => request.User == "alice");
    }

    [Fact]
    public async Task TheTestIdCookieGoesOnlyToTheEndpointsOrigin()
    {
        var (run, sut) = await PlaywrightSuite.StartAsync();
        await using var _ = run;
        await using var scope = run.CreateScope(channel: null, specName: "spec");
        var page = await scope.Services.GetRequiredService<BrowserSessions>().OpenAsync("web", "alice");

        await page.GotoAsync("orders/1");
        await page.GotoAsync(new Uri(sut.Endpoint("other"), "orders/2").ToString());

        var seen = sut.SeenBy(scope.TestId);
        seen.Single(request => request.Path == "/orders/1").ShouldBe(new SeenRequest("127.0.0.1", "/orders/1", scope.TestId, "alice", scope.TestId));
        seen.Single(request => request.Path == "/orders/2").ShouldBe(new SeenRequest("localhost", "/orders/2", scope.TestId, "alice", Cookie: null));
    }

    [Fact]
    public async Task TwoActorsBrowseInTheirOwnContexts()
    {
        var (run, sut) = await PlaywrightSuite.StartAsync();
        await using var _ = run;
        await using var scope = run.CreateScope(channel: null, specName: "spec");
        var sessions = scope.Services.GetRequiredService<BrowserSessions>();
        var alice = await sessions.OpenAsync("web", "alice");
        var bob = await sessions.OpenAsync("web", "bob");

        await alice.GotoAsync("orders/1");
        await bob.GotoAsync("orders/2");

        alice.Context.ShouldNotBeSameAs(bob.Context);
        sut.SeenBy(scope.TestId).Select(request => (request.Path, request.User)).ShouldBe([("/orders/1", "alice"), ("/orders/2", "bob")]);
        await Expect(alice.GetByTestId("order")).ToHaveTextAsync("Order 1");
    }
}
