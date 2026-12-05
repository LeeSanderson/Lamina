namespace Lamina.Sut.Deployed.Tests;

public sealed class ConnectionStringTests
{
    [Fact]
    public async Task ConnectionStringsAreReadFromConfiguration()
    {
        await using var run = await DeployedSuite.StartAsync(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Lamina:Sut:Deployed:Endpoints:web-bff"] = "http://localhost:5180",
            ["Lamina:Sut:Deployed:ConnectionStrings:kafka"] = "localhost:9092",
            ["Lamina:Sut:Deployed:ConnectionStrings:ledger"] = "Host=ledger;Database=ledger",
        });

        run.Sut.ConnectionString("kafka").ShouldBe("localhost:9092");
        run.Sut.ConnectionString("ledger").ShouldBe("Host=ledger;Database=ledger");
        run.Sut.ConnectionStringNames.ShouldBe(["kafka", "ledger"], ignoreOrder: true);
    }

    [Fact]
    public async Task AConnectionStringTheSuiteNeedsButIsNotConfiguredFailsTheRunAtOnce()
    {
        await using var neverReady = await FakeService.StartAsync(failuresBeforeReady: 1000);

        var error = await Should.ThrowAsync<InvalidOperationException>(() => DeployedSuite.StartNeedingConnectionStringsAsync(
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["Lamina:Sut:Deployed:Endpoints:web-bff"] = neverReady.BaseAddress.ToString(),
                ["Lamina:Sut:Deployed:Readiness:web-bff"] = "/health",
            },
            needs: ["kafka"]));

        error.Message.ShouldBe("The suite needs SUT connection strings that SUT provider 'deployed' doesn't have: kafka. It has: none.");
        neverReady.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task AnEmptyConnectionStringFailsTheRunAtOnce()
    {
        var error = await Should.ThrowAsync<InvalidOperationException>(() => DeployedSuite.StartAsync(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Lamina:Sut:Deployed:Endpoints:web-bff"] = "http://localhost:5180",
            ["Lamina:Sut:Deployed:ConnectionStrings:kafka"] = " ",
        }));

        error.Message.ShouldBe("Lamina:Sut:Deployed:ConnectionStrings:kafka is empty. Set it to the connection string, or remove it.");
    }

    [Fact]
    public async Task AnUnknownConnectionStringNameThrowsListingTheKnownNames()
    {
        await using var run = await DeployedSuite.StartAsync(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Lamina:Sut:Deployed:Endpoints:web-bff"] = "http://localhost:5180",
            ["Lamina:Sut:Deployed:ConnectionStrings:kafka"] = "localhost:9092",
        });

        var error = Should.Throw<ArgumentException>(() => run.Sut.ConnectionString("kafak"));

        error.Message.ShouldStartWith("Lamina:Sut:Deployed:ConnectionStrings has no connection string named 'kafak'. Known: kafka.");
    }
}
