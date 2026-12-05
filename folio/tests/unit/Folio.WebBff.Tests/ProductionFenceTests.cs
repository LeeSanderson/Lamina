using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;

namespace Folio.WebBff.Tests;

public sealed class ProductionFenceTests
{
    [Fact]
    public void TheBffRefusesToStartInProductionWhenHttpsMetadataIsNotRequired()
    {
        var builder = Builder("Production", requireHttpsMetadata: "false");

        var refused = Should.Throw<InvalidOperationException>(builder.AddBffAuthentication);

        refused.Message.ShouldBe(
            "The Web BFF refuses to start: Authentication:RequireHttpsMetadata is false and the environment is Production. " +
            "Only the acceptance profile, talking to a plain-HTTP test issuer, may turn it off.");
    }

    [Theory]
    [InlineData("Production", "true")]
    [InlineData("Production", null)]
    [InlineData("Development", "false")]
    public void TheBffStartsWhenHttpsMetadataIsRequiredOrTheEnvironmentIsNotProduction(string environment, string? requireHttpsMetadata)
    {
        var builder = Builder(environment, requireHttpsMetadata);

        Should.NotThrow(builder.AddBffAuthentication);
    }

    private static WebApplicationBuilder Builder(string environment, string? requireHttpsMetadata)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["Authentication:Authority"] = "https://identity.folio.test",
            ["Authentication:ClientId"] = "web-bff",
            ["Authentication:ClientSecret"] = "secret",
            ["Authentication:RequireHttpsMetadata"] = requireHttpsMetadata,
        });
        return builder;
    }
}
