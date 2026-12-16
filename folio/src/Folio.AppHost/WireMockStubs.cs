namespace Folio.AppHost;

internal static class WireMockStubs
{
    private const string Image = "sheyenrath/wiremock.net-alpine";

    private const string ImageTag = "2.31.0";
    private const int ContainerPort = 80;

    internal static IResourceBuilder<ContainerResource> AddWireMockStub(this IDistributedApplicationBuilder builder, string name, int hostPort) =>
        builder.AddContainer(name, Image, ImageTag)
            .WithHttpEndpoint(port: hostPort, targetPort: ContainerPort, name: "http")
            .WithHttpHealthCheck("/__admin/health");
}
