using Microsoft.Extensions.Hosting;

namespace Lamina.Runtime.Tests;

[Collection(typeof(RuntimeStateCollection))]
public sealed class FenceTests
{
    [Fact]
    public void AnEnabledRuntimeRefusesToStartInProduction()
    {
        var builder = RuntimeHost.Builder(Environments.Production, enabled: "true", secret: "s3cret");

        var error = Should.Throw<InvalidOperationException>(() => builder.AddLaminaRuntime());

        error.Message.ShouldBe(
            "Lamina:Runtime:Enabled is true, but the environment is Production. The Lamina runtime never runs in Production; " +
            "remove Lamina:Runtime:Enabled from this environment's configuration.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void AnEnabledRuntimeRefusesToStartWithoutASecret(string? secret)
    {
        var builder = RuntimeHost.Builder(Environments.Development, enabled: "true", secret: secret);

        var error = Should.Throw<InvalidOperationException>(() => builder.AddLaminaRuntime());

        error.Message.ShouldBe(
            "Lamina:Runtime:Enabled is true, but Lamina:Runtime:Secret is not set. Set it to the secret the suite sends in the Lamina-Secret header.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("false")]
    public void ADisabledRuntimeStartsAnywhereAndRegistersNothing(string? enabled)
    {
        var builder = RuntimeHost.Builder(Environments.Production, enabled: enabled, secret: null);
        var registered = builder.Services.Count;

        builder.AddLaminaRuntime();

        builder.Services.Count.ShouldBe(registered);
    }
}
