using Microsoft.Extensions.DependencyInjection;

namespace Lamina.Tests;

public sealed class ConnectionStringTests
{
    [Fact]
    public async Task ASpecSeesTheSutsConnectionStrings()
    {
        var suite = new TestSuite { ConnectionStrings = new Dictionary<string, string>(StringComparer.Ordinal) { ["kafka"] = "localhost:9092" } };
        await using var run = await suite.StartAsync(TestContext.Current.CancellationToken);
        await using var scope = run.CreateScope(channel: null, specName: "spec");

        var sut = scope.Services.GetRequiredService<ISystemUnderTest>();

        sut.ConnectionStringNames.ShouldBe(["kafka"]);
        sut.ConnectionString("kafka").ShouldBe("localhost:9092");
    }

    [Fact]
    public async Task AConnectionStringTheSuiteNeedsButTheSutDoesNotHaveFailsTheRunBeforeReadiness()
    {
        var suite = new TestSuite(b => b.RequireConnectionString("kafka").RequireConnectionString("ledger"))
        {
            ConnectionStrings = new Dictionary<string, string>(StringComparer.Ordinal) { ["kafka"] = "localhost:9092" },
        };

        var error = await Should.ThrowAsync<InvalidOperationException>(() => suite.StartAsync(TestContext.Current.CancellationToken));

        error.Message.ShouldBe("The suite needs SUT connection strings that SUT provider 'fake' doesn't have: ledger. It has: kafka.");
        suite.Events.ShouldNotContain("sut ready");
        suite.Events.ShouldContain("sut disposed");
    }

    [Fact]
    public async Task ASutWithNoConnectionStringsFailsANeededOneSayingItHasNone()
    {
        var suite = new TestSuite(b => b.RequireConnectionString("kafka"));

        var error = await Should.ThrowAsync<InvalidOperationException>(() => suite.StartAsync(TestContext.Current.CancellationToken));

        error.Message.ShouldBe("The suite needs SUT connection strings that SUT provider 'fake' doesn't have: kafka. It has: none.");
    }

    [Fact]
    public async Task ASutThatDoesNotImplementConnectionStringsThrowsForAnyName()
    {
        ISystemUnderTest sut = new EndpointOnlySut();

        sut.ConnectionStringNames.ShouldBeEmpty();
        var error = Should.Throw<ArgumentException>(() => sut.ConnectionString("kafka"));
        error.Message.ShouldStartWith("The SUT has no connection string named 'kafka'. Known: none.");
        await sut.DisposeAsync();
    }

    private sealed class EndpointOnlySut : ISystemUnderTest
    {
        public IReadOnlyDictionary<string, string> Metadata { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

        public Uri Endpoint(string name) => new($"http://{name}.test");

        public Task WaitUntilReadyAsync(CancellationToken ct) => Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
