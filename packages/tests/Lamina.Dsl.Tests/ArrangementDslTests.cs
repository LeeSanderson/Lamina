namespace Lamina.Dsl.Tests;

public sealed class ArrangementDslTests
{
    [Fact]
    public async Task OnAnotherChannelAnArrangementDslGetsTheDefaultChannelsDriver()
    {
        await using var run = await PinningSuite.StartAsync(b => b
            .AddDriver<IShelf, ApiShelf>("api")
            .AddDriver<IShelf, WebShelf>("web"));
        await using var web = run.CreateScope(channel: "web", specName: "spec");

        web.Services.GetRequiredService<StockroomDsl>().Shelf.ShouldBeOfType<ApiShelf>();
        web.Services.GetRequiredService<ShopfloorDsl>().Shelf.ShouldBeOfType<WebShelf>();
    }

    [Fact]
    public async Task OnTheDefaultChannelAnArrangementDslSharesTheSpecsDriver()
    {
        await using var run = await PinningSuite.StartAsync(b => b
            .AddDriver<IShelf, ApiShelf>("api")
            .AddDriver<IShelf, WebShelf>("web"));
        await using var api = run.CreateScope(channel: "api", specName: "spec");

        api.Services.GetRequiredService<StockroomDsl>().Shelf.ShouldBeSameAs(api.Services.GetRequiredService<ShopfloorDsl>().Shelf);
    }

    [Fact]
    public async Task AnArrangementDslsOtherParametersResolveAsUsual()
    {
        await using var run = await PinningSuite.StartAsync(b => b.AddDriver<IShelf, ApiShelf>("api"));
        await using var web = run.CreateScope(channel: "web", specName: "spec");

        web.Services.GetRequiredService<StockroomDsl>().Catalogue.ShouldBeSameAs(web.Services.GetRequiredService<ICatalogue>());
    }

    [Fact]
    public async Task APinnedResolutionAddsNoFooterNote()
    {
        await using var run = await PinningSuite.StartAsync(b => b.AddDriver<IShelf, ApiShelf>("api"));
        await using var web = run.CreateScope(channel: "web", specName: "spec");

        web.Services.GetRequiredService<StockroomDsl>().Shelf.ShouldBeOfType<ApiShelf>();

        web.Summary.ShouldBe($"Test {web.TestId} on 'web' · aliases: none");
    }

    [Fact]
    public async Task APinnedCapabilityWithNoDefaultChannelDriverFailsTheRunBeforeTheSutStarts()
    {
        var suite = new PinningSuite(b => b.AddDriver<IShelf, WebShelf>("web"));

        var failure = await Should.ThrowAsync<InvalidOperationException>(() => suite.StartAsync(TestContext.Current.CancellationToken));

        failure.Message.ShouldBe("Arrangement DSL StockroomDsl is pinned to the default channel 'api', but IShelf has no driver there. Drivers: web.");
        suite.Sut.Started.ShouldBeFalse();
    }
}
