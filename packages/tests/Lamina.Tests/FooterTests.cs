namespace Lamina.Tests;

public sealed class FooterTests
{
    [Fact]
    public async Task ANoteAddedToTheScopeJoinsTheFooter()
    {
        await using var run = await TestSuite.StartAsync(_ => { });
        await using var scope = run.CreateScope(channel: null, specName: "spec");

        scope.AddFooterNote("page: /orders/7");

        scope.Summary.ShouldBe($"Test {scope.TestId} on 'api' · aliases: none · page: /orders/7");
    }
}
