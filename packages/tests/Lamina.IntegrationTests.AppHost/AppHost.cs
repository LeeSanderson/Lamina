using Lamina.Stubs.WireMock;

const string service = "../Lamina.IntegrationTests.Service";

var builder = DistributedApplication.CreateBuilder(args);

builder.AddContainer("payment-provider", WireMockImage.Image)
    .WithImageTag(WireMockImage.Tag)
    .WithHttpEndpoint(targetPort: 80, name: "http")
    .WithHttpHealthCheck("/__admin/health");

builder.AddDotnetProject("greeter", service)
    .WithEnvironment("Greeting", builder.Configuration["Greeting"] ?? "hello")
    .WithEnvironment("Lamina__Runtime__Enabled", "true")
    .WithEnvironment("Lamina__Runtime__Secret", builder.Configuration["RuntimeSecret"] ?? "integration-tests-runtime-secret")
    .WithHttpHealthCheck("/health");

builder.AddDotnetProject("late", service)
    .WithEnvironment("HealthyAfter", builder.Configuration["LateBy"] ?? "00:00:03")
    .WithHttpHealthCheck("/health");

// A resource that's only a connection string, as a SUT's Kafka is to the suite.
builder.Configuration["ConnectionStrings:ledger"] ??= "Host=ledger;Database=ledger";
builder.AddConnectionString("ledger");

await builder.Build().RunAsync().ConfigureAwait(false);
