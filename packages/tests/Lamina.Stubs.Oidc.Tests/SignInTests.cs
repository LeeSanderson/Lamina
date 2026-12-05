using System.Net;
using System.Net.Http.Json;
using Lamina.Drivers.Http;

namespace Lamina.Stubs.Oidc.Tests;

public sealed class SignInTests
{
    [Fact]
    public async Task AnArrangedUserSignsInThroughTheCodeFlowWithTheirClaims()
    {
        await using var world = await SignInWorld.CreateAsync();
        await using var spec = world.Spec("spec");
        var chris = spec.Aliases.For("Chris");
        await spec.Services.GetRequiredService<IdentityStub>().WillSignIn(chris, ["customer", "staff"]);

        var claims = await SignedInClaimsAsync(spec, chris);

        claims["sub"].ShouldBe([chris]);
        claims["name"].ShouldBe([chris]);
        claims["email"].ShouldBe([$"{chris}@folio.test"]);
        claims["role"].ShouldBe(["customer", "staff"], ignoreOrder: true);
    }

    [Fact]
    public async Task ArrangedClaimsOverrideAndAddToTheDefaults()
    {
        await using var world = await SignInWorld.CreateAsync();
        await using var spec = world.Spec("spec");
        var chris = spec.Aliases.For("Chris");
        await spec.Services.GetRequiredService<IdentityStub>().WillSignIn(
            chris,
            ["customer"],
            new Dictionary<string, string>(StringComparer.Ordinal) { ["email"] = "chris@example.test", ["tier"] = "gold" });

        var claims = await SignedInClaimsAsync(spec, chris);

        claims["email"].ShouldBe(["chris@example.test"]);
        claims["tier"].ShouldBe(["gold"]);
        claims["role"].ShouldBe(["customer"]);
    }

    [Fact]
    public async Task AUserWithNoArrangedSignInIsShownAnErrorPage()
    {
        await using var world = await SignInWorld.CreateAsync();
        await using var spec = world.Spec("spec");
        var chris = spec.Aliases.For("Chris");
        var session = spec.Services.GetRequiredService<SutHttpClients>().Session("app", chris);

        using var refused = await Headless.SignInAsync(session);

        refused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        refused.RequestMessage!.RequestUri!.AbsolutePath.ShouldBe("/authorize");
        (await refused.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            .ShouldContain($"No sign-in is arranged for user &#x27;{chris}&#x27; in test {spec.TestId}.");
    }

    [Fact]
    public async Task ASignInArrangedByAnotherSpecDoesNotApprove()
    {
        await using var world = await SignInWorld.CreateAsync();
        await using var theirs = world.Spec("theirs");
        await using var mine = world.Spec("mine");
        var theirChris = theirs.Aliases.For("Chris");
        await theirs.Services.GetRequiredService<IdentityStub>().WillSignIn(theirChris, ["staff"]);
        var session = mine.Services.GetRequiredService<SutHttpClients>().Session("app", theirChris);

        using var refused = await Headless.SignInAsync(session);

        refused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AnArrangementThatIsNotKeyedToTheSpecIsRefused()
    {
        await using var world = await SignInWorld.CreateAsync();
        await using var spec = world.Spec("spec");

        var refused = await Should.ThrowAsync<InvalidOperationException>(
            () => spec.Services.GetRequiredService<IdentityStub>().WillSignIn("Chris", ["staff"]));

        refused.Message.ShouldContain("the sign-in of 'Chris' isn't keyed to this spec");
    }

    [Fact]
    public async Task ASpecsSignInsAreRemovedWhenItEnds()
    {
        await using var world = await SignInWorld.CreateAsync();
        string testId;
        string chris;
        await using (var spec = world.Spec("spec"))
        {
            (testId, chris) = (spec.TestId, spec.Aliases.For("Chris"));
            await spec.Services.GetRequiredService<IdentityStub>().WillSignIn(chris, ["staff"]);
        }

        using var raw = new RawProtocol(world);
        using var refused = await raw.AuthorizeAsync(raw.AuthorizeParameters(), $"lamina.test={testId},lamina.user={chris}");

        refused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task SigningOutReturnsThroughTheClientsRegisteredPostLogoutRedirect()
    {
        await using var world = await SignInWorld.CreateAsync();
        await using var spec = world.Spec("spec");
        var chris = spec.Aliases.For("Chris");
        await spec.Services.GetRequiredService<IdentityStub>().WillSignIn(chris, []);
        await SignedInClaimsAsync(spec, chris);
        var session = spec.Services.GetRequiredService<SutHttpClients>().Session("app", chris);

        using var signedOut = await session.GetAsync(new Uri("logout", UriKind.Relative), TestContext.Current.CancellationToken);

        signedOut.StatusCode.ShouldBe(HttpStatusCode.OK);
        signedOut.RequestMessage!.RequestUri.ShouldBe(new Uri(world.App, "signed-out"));
    }

    private static async Task<Dictionary<string, string[]>> SignedInClaimsAsync(SpecScope spec, string user)
    {
        var session = spec.Services.GetRequiredService<SutHttpClients>().Session("app", user);
        using var signedIn = await Headless.SignInAsync(session);
        signedIn.StatusCode.ShouldBe(HttpStatusCode.OK, await signedIn.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return (await signedIn.Content.ReadFromJsonAsync<Dictionary<string, string[]>>(TestContext.Current.CancellationToken)).ShouldNotBeNull();
    }
}
