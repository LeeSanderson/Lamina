using System.Net;

namespace Lamina.Stubs.Oidc.Tests;

public sealed class ClientMismatchTests
{
    [Fact]
    public async Task AnUnknownClientIsRefusedWithAPageNamingIt()
    {
        await using var world = await SignInWorld.CreateAsync();
        using var raw = new RawProtocol(world);
        var parameters = raw.AuthorizeParameters();
        parameters["client_id"] = "nobody";

        using var refused = await raw.AuthorizeAsync(parameters, baggage: null);

        refused.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await refused.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            .ShouldContain("client_id &#x27;nobody&#x27; isn&#x27;t a registered client. Registered: app.");
    }

    [Fact]
    public async Task ARedirectUriTheClientDidNotRegisterIsRefusedWithAPageNamingIt()
    {
        await using var world = await SignInWorld.CreateAsync();
        using var raw = new RawProtocol(world);
        var parameters = raw.AuthorizeParameters();
        parameters["redirect_uri"] = "http://localhost:1/elsewhere";

        using var refused = await raw.AuthorizeAsync(parameters, baggage: null);

        refused.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var page = await refused.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        page.ShouldContain("redirect_uri &#x27;http://localhost:1/elsewhere&#x27; isn&#x27;t registered for client &#x27;app&#x27;.");
        refused.Headers.Location.ShouldBeNull();
    }

    [Fact]
    public async Task AWrongClientSecretIsRefusedByName()
    {
        await using var world = await SignInWorld.CreateAsync();
        using var raw = new RawProtocol(world);

        var (status, body) = await raw.TokenAsync(raw.TokenForm("any-code"), "wrong-secret");

        status.ShouldBe(HttpStatusCode.Unauthorized);
        body["error"]!.GetValue<string>().ShouldBe("invalid_client");
        body["error_description"]!.GetValue<string>().ShouldBe("The client_secret for client 'app' doesn't match the configured one.");
    }

    [Fact]
    public async Task ACodeVerifierThatDoesNotMatchTheChallengeIsRefused()
    {
        await using var world = await SignInWorld.CreateAsync();
        await using var spec = world.Spec("spec");
        var chris = spec.Aliases.For("Chris");
        await spec.Services.GetRequiredService<IdentityStub>().WillSignIn(chris, []);
        using var raw = new RawProtocol(world);
        var form = raw.TokenForm(await raw.CodeAsync(spec.TestId, chris));
        form["code_verifier"] = "another-verifier-that-is-long-enough-for-pkce-0123456789";

        var (status, body) = await raw.TokenAsync(form, SignInWorld.ClientSecret);

        status.ShouldBe(HttpStatusCode.BadRequest);
        body["error"]!.GetValue<string>().ShouldBe("invalid_grant");
        body["error_description"]!.GetValue<string>().ShouldBe("The code_verifier doesn't match the code_challenge sent to /authorize.");
    }

    [Fact]
    public async Task ACodeCanBeRedeemedOnlyOnce()
    {
        await using var world = await SignInWorld.CreateAsync();
        await using var spec = world.Spec("spec");
        var chris = spec.Aliases.For("Chris");
        await spec.Services.GetRequiredService<IdentityStub>().WillSignIn(chris, []);
        using var raw = new RawProtocol(world);
        var form = raw.TokenForm(await raw.CodeAsync(spec.TestId, chris));

        var (first, _) = await raw.TokenAsync(form, SignInWorld.ClientSecret);
        var (second, body) = await raw.TokenAsync(form, SignInWorld.ClientSecret);

        first.ShouldBe(HttpStatusCode.OK);
        second.ShouldBe(HttpStatusCode.BadRequest);
        body["error"]!.GetValue<string>().ShouldBe("invalid_grant");
    }

    [Fact]
    public async Task TheIssuerOffersNoRefreshGrant()
    {
        await using var world = await SignInWorld.CreateAsync();
        using var raw = new RawProtocol(world);
        var form = new Dictionary<string, string>(StringComparer.Ordinal) { ["grant_type"] = "refresh_token", ["refresh_token"] = "anything" };

        var (status, body) = await raw.TokenAsync(form, SignInWorld.ClientSecret);

        status.ShouldBe(HttpStatusCode.BadRequest);
        body["error"]!.GetValue<string>().ShouldBe("unsupported_grant_type");
    }

    [Fact]
    public async Task APostLogoutRedirectTheClientDidNotRegisterIsRefusedWithAPageNamingIt()
    {
        await using var world = await SignInWorld.CreateAsync();
        await using var spec = world.Spec("spec");
        var chris = spec.Aliases.For("Chris");
        await spec.Services.GetRequiredService<IdentityStub>().WillSignIn(chris, []);
        using var raw = new RawProtocol(world);
        var (_, tokens) = await raw.TokenAsync(raw.TokenForm(await raw.CodeAsync(spec.TestId, chris)), SignInWorld.ClientSecret);

        using var refused = await raw.EndSessionAsync(tokens["id_token"]!.GetValue<string>(), new Uri("http://localhost:1/elsewhere"));

        refused.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await refused.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            .ShouldContain("post_logout_redirect_uri &#x27;http://localhost:1/elsewhere&#x27; isn&#x27;t registered for client &#x27;app&#x27;.");
    }

    [Fact]
    public async Task AClientWithNoRedirectUrisStopsTheIssuerStarting()
    {
        var builder = SignInWorld.Builder(new Uri("http://localhost:1"), new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["Lamina:Runtime:Secret"] = SignInWorld.Secret,
            ["Issuer:Clients:0:ClientId"] = "web-bff",
            ["Issuer:Clients:0:ClientSecret"] = "secret",
        });

        var failure = Should.Throw<InvalidOperationException>(() => Issuer.IssuerApp.Build(builder));

        failure.Message.ShouldBe("The OIDC issuer can't start: Issuer:Clients:0 (client 'web-bff') has no RedirectUris.");
    }
}
