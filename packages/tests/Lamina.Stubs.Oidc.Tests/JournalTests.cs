using System.Net;
using System.Text.Json.Nodes;
using Lamina.Drivers.Http;

namespace Lamina.Stubs.Oidc.Tests;

public sealed class JournalTests
{
    [Fact]
    public async Task AFailingSpecGetsTheIssuersRecordOfItsOwnSignInAttemptsWithTheirOutcomes()
    {
        await using var world = await SignInWorld.CreateAsync();
        await using var mine = world.Spec("mine");
        await using var theirs = world.Spec("theirs");
        var chris = mine.Aliases.For("Chris");
        await mine.Services.GetRequiredService<IdentityStub>().WillSignIn(chris, ["customer"]);
        await SignInAsync(mine, chris);
        await SignInAsync(mine, mine.Aliases.For("Sam"));
        var theirSam = theirs.Aliases.For("Sam");
        await theirs.Services.GetRequiredService<IdentityStub>().WillSignIn(theirSam, ["staff"]);
        await SignInAsync(theirs, theirSam);

        var sink = new RecordingSink();
        await mine.CollectEvidenceAsync(sink);

        var (bytes, contentType) = sink.Files["identity-journal.json"];
        contentType.ShouldBe("application/json");
        var journal = JsonNode.Parse(bytes).ShouldBeOfType<JsonArray>();
        journal.Select(entry => $"{entry!["endpoint"]} {entry["user"]} {entry["outcome"]}").ShouldBe(
        [
            $"authorize {chris} approved",
            $"token {chris} issued",
            $"authorize {mine.Aliases.For("Sam")} refused",
        ]);
        journal[2]!["detail"]!.GetValue<string>().ShouldStartWith("No sign-in is arranged for user");
    }

    [Fact]
    public async Task ASpecThatNeverSignedInAttachesAnEmptyJournal()
    {
        await using var world = await SignInWorld.CreateAsync();
        await using var spec = world.Spec("quiet");

        var sink = new RecordingSink();
        await spec.CollectEvidenceAsync(sink);

        JsonNode.Parse(sink.Files["identity-journal.json"].Bytes).ShouldBeOfType<JsonArray>().ShouldBeEmpty();
    }

    [Fact]
    public async Task TheAdminApiRefusesCallsWithoutTheSecret()
    {
        await using var world = await SignInWorld.CreateAsync();
        using var http = new HttpClient();

        using var refused = await http.GetAsync(new Uri(world.Identity, "_lamina/oidc/journal/abc"), TestContext.Current.CancellationToken);

        refused.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private static async Task SignInAsync(SpecScope spec, string user)
    {
        using var response = await Headless.SignInAsync(spec.Services.GetRequiredService<SutHttpClients>().Session("app", user));
    }

    private sealed class RecordingSink : IEvidenceSink
    {
        public Dictionary<string, (byte[] Bytes, string ContentType)> Files { get; } = new(StringComparer.Ordinal);

        public void AddFile(string name, byte[] bytes, string contentType) => Files.Add(name, (bytes, contentType));

        public void AddText(string name, string value)
        {
        }
    }
}
