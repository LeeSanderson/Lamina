using System.Net.Http.Json;

namespace Lamina.Drivers.Http.Tests;

public sealed class CorrelationTests
{
    [Fact]
    public async Task EveryRequestCarriesTheSpecsTestIdAsBaggage()
    {
        await using var run = await HttpSuite.StartAsync(lamina => lamina.AddHttpClient("web-bff"));
        await using var first = run.CreateScope(channel: null, specName: "first");
        await using var second = run.CreateScope(channel: null, specName: "second");

        var firstEcho = await GetEchoAsync(first);
        var secondEcho = await GetEchoAsync(second);

        Baggage(firstEcho).ShouldBe([new("lamina.test", first.TestId)]);
        Baggage(secondEcho).ShouldBe([new("lamina.test", second.TestId)]);
    }

    private static async Task<Echo> GetEchoAsync(SpecScope scope)
    {
        var client = scope.Services.GetRequiredService<SutHttpClients>().For("web-bff");
        return (await client.GetFromJsonAsync<Echo>("api/books", TestContext.Current.CancellationToken)).ShouldNotBeNull();
    }

    private static IReadOnlyList<KeyValuePair<string, string?>> Baggage(Echo echo) => LaminaBaggage.Parse(echo.Baggage);
}
