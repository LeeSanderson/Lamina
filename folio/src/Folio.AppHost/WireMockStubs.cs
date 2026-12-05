namespace Folio.AppHost;

// The acceptance profile's third-party stubs: one WireMock container each, on a pinned host port so the suites' committed
// Deployed settings can name it.
internal static class WireMockStubs
{
    private const string Image = "sheyenrath/wiremock.net-alpine";

    // Pinned so start-up time and stub behaviour can't change without a code change. Keep it in step with
    // Lamina.Stubs.WireMock's WireMockImage.Tag, the image Lamina's admin client is checked against.
    private const string ImageTag = "2.31.0";
    private const int ContainerPort = 80;

    internal static IResourceBuilder<ContainerResource> AddWireMockStub(this IDistributedApplicationBuilder builder, string name, int hostPort) =>
        builder.AddContainer(name, Image, ImageTag)
            .WithHttpEndpoint(port: hostPort, targetPort: ContainerPort, name: "http")
            .WithHttpHealthCheck("/__admin/health");
}
