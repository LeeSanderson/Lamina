using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Lamina.Stubs.WireMock;

namespace Folio.AppHost.Tests;

public sealed class WireMockStubImageTests
{
    [Theory]
    [InlineData("payment-provider")]
    [InlineData("carrier")]
    public async Task AWireMockStubRunsTheImageLaminasAdminClientIsCheckedAgainst(string stub)
    {
        await using var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.Folio_AppHost>(
            ["--Profile", "acceptance"], TestContext.Current.CancellationToken);

        var image = builder.Resources.Single(resource => resource.Name == stub).Annotations.OfType<ContainerImageAnnotation>().Single();

        image.Image.ShouldBe(WireMockImage.Image);
        image.Tag.ShouldBe(WireMockImage.Tag);
    }
}
