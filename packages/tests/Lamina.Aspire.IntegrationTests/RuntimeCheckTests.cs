namespace Lamina.Aspire.IntegrationTests;

public sealed class RuntimeCheckTests
{
    private const string Secret = "integration-tests-runtime-secret";

    [Fact]
    public async Task TheRuntimeCheckPassesAgainstAServiceWithTheRuntimeEnabled()
    {
        var suite = new AspireSuite { Also = b => ExpectGreeterRuntime(b, Secret) };

        await using var run = await suite.StartAsync(TestContext.Current.CancellationToken);

        run.StartLine.ShouldEndWith(" Runtime checked: greeter.");
    }

    [Fact]
    public async Task TheRuntimeCheckFailsTheRunReadablyWhenTheSecretIsWrong()
    {
        var suite = new AspireSuite { Also = b => ExpectGreeterRuntime(b, "not-the-secret") };

        var error = await Should.ThrowAsync<InvalidOperationException>(() => suite.StartAsync(TestContext.Current.CancellationToken));

        error.Message.ShouldMatch(
            @"^The runtime check failed:\n- greeter: GET http://localhost:\d+/_lamina/echo answered 401, so Lamina:Runtime:Secret doesn't match the service's\.$");
    }

    [Fact]
    public async Task TheRuntimeCheckFailsTheRunReadablyWhenTheRuntimeIsNotEnabled()
    {
        var suite = new AspireSuite
        {
            Also = b =>
            {
                b.Configuration["Lamina:Runtime:Secret"] = Secret;
                b.ExpectRuntime("late");
            },
        };

        var error = await Should.ThrowAsync<InvalidOperationException>(() => suite.StartAsync(TestContext.Current.CancellationToken));

        error.Message.ShouldMatch(
            @"^The runtime check failed:\n- late: GET http://localhost:\d+/_lamina/echo answered 404, so the Lamina runtime isn't enabled there or MapLaminaEndpoints isn't called\.$");
    }

    private static void ExpectGreeterRuntime(LaminaBuilder builder, string secret)
    {
        builder.Configuration["Lamina:Runtime:Secret"] = secret;
        builder.ExpectRuntime("greeter");
    }
}
