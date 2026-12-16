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

builder.Configuration["ConnectionStrings:ledger"] ??= "Host=ledger;Database=ledger";
builder.AddConnectionString("ledger");

if (args.Contains(withKafka, StringComparer.Ordinal))
{
    var kafka = builder.AddIntegrationKafka();

    builder.AddDotnetProject("relay", service)
        .WithReference(kafka)
        .WaitFor(kafka)
        .WithEnvironment("Lamina__Runtime__Enabled", "true")
        .WithEnvironment("Lamina__Runtime__Secret", runtimeSecret);
}

await builder.Build().RunAsync().ConfigureAwait(false);
