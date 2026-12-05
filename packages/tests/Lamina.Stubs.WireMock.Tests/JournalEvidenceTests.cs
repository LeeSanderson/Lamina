using System.Text.Json.Nodes;

namespace Lamina.Stubs.WireMock.Tests;

public sealed class JournalEvidenceTests
{
    [Fact]
    public async Task ARegisteredStubAttachesTheRequestsCarryingTheTestIdInTheirUrlBodyOrBaggageOnceEachOldestFirst()
    {
        await using var server = new ProviderServer();
        await using var run = await server.StartRunAsync();
        await using var mine = run.CreateScope(channel: null, specName: "mine");
        await using var theirs = run.CreateScope(channel: null, specName: "theirs");
        var myCard = mine.Aliases.For("visa");
        var theirCard = theirs.Aliases.For("visa");

        await server.SendAsync(HttpMethod.Post, "payments", new { cardToken = myCard }, baggage: null);
        await server.SendAsync(HttpMethod.Get, $"payments?reference=order-{myCard}", body: null, baggage: null);
        await server.SendAsync(HttpMethod.Post, "payments", new { cardToken = theirCard }, baggage: $"lamina.test={theirs.TestId}");
        await server.SendAsync(HttpMethod.Post, "retries", new { attempt = 2 }, baggage: $"lamina.test={mine.TestId}");
        await server.SendAsync(HttpMethod.Post, "refunds", new { cardToken = myCard }, baggage: $"lamina.test = {mine.TestId}");
        await server.SendAsync(HttpMethod.Post, "notes", new { attempt = 3 }, baggage: $"lamina.test={theirs.TestId},note=see-{mine.TestId}");

        var sink = new RecordingSink();
        await mine.CollectEvidenceAsync(sink);

        var (bytes, contentType) = sink.Files["payment-provider-journal.json"];
        contentType.ShouldBe("application/json");
        var journal = JsonNode.Parse(bytes).ShouldBeOfType<JsonArray>();
        journal.Select(entry => entry!["Request"]!["Url"]!.GetValue<string>()).ShouldBe(
        [
            new Uri(server.Url, "payments").ToString(),
            new Uri(server.Url, $"payments?reference=order-{myCard}").ToString(),
            new Uri(server.Url, "retries").ToString(),
            new Uri(server.Url, "refunds").ToString(),
        ]);
    }

    [Fact]
    public async Task ASpecWithNoRequestsAttachesAnEmptyJournal()
    {
        await using var server = new ProviderServer();
        await using var run = await server.StartRunAsync();
        await using var scope = run.CreateScope(channel: null, specName: "quiet");

        var sink = new RecordingSink();
        await scope.CollectEvidenceAsync(sink);

        JsonNode.Parse(sink.Files["payment-provider-journal.json"].Bytes).ShouldBeOfType<JsonArray>().ShouldBeEmpty();
    }
}
