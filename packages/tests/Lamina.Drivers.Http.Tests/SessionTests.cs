using System.Net.Http.Json;

namespace Lamina.Drivers.Http.Tests;

public sealed class SessionTests
{
    [Fact]
    public async Task ASessionsRequestsCarryTheTestIdAndItsUserAsBaggage()
    {
        await using var run = await HttpSuite.StartAsync(lamina => lamina.AddHttpClient("web-bff"));
        await using var scope = run.CreateScope(channel: null, specName: "spec");

        var session = scope.Services.GetRequiredService<SutHttpClients>().Session("web-bff", "chris-k3f9");
        var echo = await GetEchoAsync(session);

        LaminaBaggage.Parse(echo.Baggage).ShouldBe([new("lamina.test", scope.TestId), new("lamina.user", "chris-k3f9")], ignoreOrder: true);
    }

    [Fact]
    public async Task ASessionKeepsTheCookiesItIsGivenAcrossARedirectAndAfter()
    {
        await using var run = await HttpSuite.StartAsync(lamina => lamina.AddHttpClient("web-bff"));
        await using var scope = run.CreateScope(channel: null, specName: "spec");
        var session = scope.Services.GetRequiredService<SutHttpClients>().Session("web-bff", "chris-k3f9");

        using var redirected = await session.PostAsync(new Uri("cookies/signed-in", UriKind.Relative), content: null, TestContext.Current.CancellationToken);
        var afterRedirect = await redirected.Content.ReadFromJsonAsync<Echo>(TestContext.Current.CancellationToken);
        var later = await GetEchoAsync(session);

        afterRedirect.ShouldNotBeNull().Cookie.ShouldBe("signed-in=set");
        later.Cookie.ShouldBe("signed-in=set");
    }

    [Fact]
    public async Task EachUserHasTheirOwnCookies()
    {
        await using var run = await HttpSuite.StartAsync(lamina => lamina.AddHttpClient("web-bff"));
        await using var scope = run.CreateScope(channel: null, specName: "spec");
        var clients = scope.Services.GetRequiredService<SutHttpClients>();
        using var signedIn = await clients.Session("web-bff", "chris-k3f9").PostAsync(new Uri("cookies/signed-in", UriKind.Relative), content: null, TestContext.Current.CancellationToken);

        var other = await GetEchoAsync(clients.Session("web-bff", "sam-k3f9"));
        var plain = await GetEchoAsync(clients.For("web-bff"));

        other.Cookie.ShouldBeEmpty();
        plain.Cookie.ShouldBeEmpty();
    }

    [Fact]
    public async Task AskingForTheSameUsersSessionAgainReturnsTheSameSession()
    {
        await using var run = await HttpSuite.StartAsync(lamina => lamina.AddHttpClient("web-bff"));
        await using var scope = run.CreateScope(channel: null, specName: "spec");
        var clients = scope.Services.GetRequiredService<SutHttpClients>();

        clients.Session("web-bff", "chris-k3f9").ShouldBeSameAs(clients.Session("web-bff", "chris-k3f9"));
    }

    private static async Task<Echo> GetEchoAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<Echo>("echo", TestContext.Current.CancellationToken)).ShouldNotBeNull();
}
