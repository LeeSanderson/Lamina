namespace Lamina.Runtime.AspNetCore.Tests;

public sealed class MiddlewareTests
{
    [Fact]
    public async Task TheTestIdInTheBaggageHeaderBecomesTheRequestsContext()
    {
        await using var app = await RuntimeApp.StartAsync();

        var testId = await GetContextAsync(app, request => request.Headers.Add("baggage", "other=x, lamina.test = t-1"));

        testId.ShouldBe("t-1");
    }

    [Fact]
    public async Task RepeatedBaggageHeadersAreReadTogether()
    {
        await using var app = await RuntimeApp.StartAsync();

        var testId = await GetContextAsync(app, request => request.Headers.Add("baggage", ["other=x", "lamina.test=t-2"]));

        testId.ShouldBe("t-2");
    }

    [Fact]
    public async Task TheLaminaTestCookieBecomesTheRequestsContext()
    {
        await using var app = await RuntimeApp.StartAsync();

        var testId = await GetContextAsync(app, request => request.Headers.Add("Cookie", "session=abc; lamina-test=t-3"));

        testId.ShouldBe("t-3");
    }

    [Fact]
    public async Task TheBaggageHeaderWinsOverTheCookie()
    {
        await using var app = await RuntimeApp.StartAsync();

        var testId = await GetContextAsync(app, request =>
        {
            request.Headers.Add("baggage", "lamina.test=from-header");
            request.Headers.Add("Cookie", "lamina-test=from-cookie");
        });

        testId.ShouldBe("from-header");
    }

    [Fact]
    public async Task ARequestWithNoTestIdHasNoContext()
    {
        await using var app = await RuntimeApp.StartAsync();

        var testId = await GetContextAsync(app, request => request.Headers.Add("baggage", "other=x"));

        testId.ShouldBe("none");
    }

    [Fact]
    public async Task LogsWhileHandlingARequestCarryItsTestId()
    {
        await using var app = await RuntimeApp.StartAsync();

        await GetContextAsync(app, request => request.Headers.Add("baggage", "lamina.test=t-4"));
        await GetContextAsync(app, _ => { });

        app.Logs.Entries.Where(entry => entry.Message == "handled").ShouldBe([("handled", "t-4"), ("handled", null)]);
    }

    [Fact]
    public async Task ADisabledRuntimeLeavesRequestsAlone()
    {
        await using var app = await RuntimeApp.StartAsync(enabled: false);

        var testId = await GetContextAsync(app, request =>
        {
            request.Headers.Add("baggage", "lamina.test=t-5");
            request.Headers.Add("Cookie", "lamina-test=t-5");
        });

        testId.ShouldBe("none");
        app.Logs.Entries.Where(entry => entry.Message == "handled").ShouldBe([("handled", null)]);
    }

    private static async Task<string> GetContextAsync(RuntimeApp app, Action<HttpRequestMessage> configure)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/context", UriKind.Relative));
        configure(request);
        using var response = await app.Http.SendAsync(request, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
    }
}
