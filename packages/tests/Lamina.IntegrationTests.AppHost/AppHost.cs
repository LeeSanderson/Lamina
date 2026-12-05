using Lamina.IntegrationTests.AppHost;
using Lamina.Stubs.WireMock;

const string service = "../Lamina.IntegrationTests.Service";
const string withKafka = "--with-kafka";
const string runtimeSecretDefault = "integration-tests-runtime-secret";

var builder = DistributedApplication.CreateBuilder([.. args.Where(arg => arg != withKafka)]);
var runtimeSecret = builder.Configuration["RuntimeSecret"] ?? runtimeSecretDefault;

builder.AddContainer("payment-provider", WireMockImage.Image)
    .WithImageTag(WireMockImage.Tag)
    .WithHttpEndpoint(targetPort: 80, name: "http")
    .WithHttpHealthCheck("/__admin/health");

builder.AddDotnetProject("greeter", service)
    .WithEnvironment("Greeting", builder.Configuration["Greeting"] ?? "hello")
    .WithEnvironment("Lamina__Runtime__Enabled", "true")
    .WithEnvironment("Lamina__Runtime__Secret", runtimeSecret)
    .WithHttpHealthCheck("/health");

builder.AddDotnetProject("late", service)
    .WithEnvironment("HealthyAfter", builder.Configuration["LateBy"] ?? "00:00:03")
    .WithHttpHealthCheck("/health");

// A resource that's only a connection string, as a SUT's Kafka is to the suite.
builder.Configuration["ConnectionStrings:ledger"] ??= "Host=ledger;Database=ledger";
builder.AddConnectionString("ledger");

// Only the Kafka integration tests pay for a broker.
if (args.Contains(withKafka, StringComparer.Ordinal))
{
    var kafka = builder.AddIntegrationKafka();

    // The relay is a worker, with no launch profile to name its environment, and the runtime refuses to run in Production.
    builder.AddDotnetProject("relay", "../Lamina.IntegrationTests.KafkaRelay")
        .WithReference(kafka)
        .WaitFor(kafka)
        .WithEnvironment("DOTNET_ENVIRONMENT", "Development")
        .WithEnvironment("Lamina__Runtime__Enabled", "true")
        .WithEnvironment("Lamina__Runtime__Secret", runtimeSecret);
}

await builder.Build().RunAsync().ConfigureAwait(false);
