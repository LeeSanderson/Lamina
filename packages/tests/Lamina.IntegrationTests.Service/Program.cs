using System.Globalization;
using Confluent.Kafka;
using Lamina.IntegrationTests.Service;
using Lamina.Runtime;
using Lamina.Runtime.AspNetCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

const string kafka = "kafka";

var builder = WebApplication.CreateBuilder(args);
var healthyAfter = TimeSpan.Parse(builder.Configuration["HealthyAfter"] ?? "00:00:00", CultureInfo.InvariantCulture);
var started = TimeProvider.System.GetTimestamp();
builder.Services.AddHealthChecks().AddCheck(
    "warm-up",
    () => TimeProvider.System.GetElapsedTime(started) >= healthyAfter ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy("Still warming up."));
builder.AddLaminaRuntime();

// Only the instance the AppHost gives a Kafka reference relays.
if (builder.Configuration.GetConnectionString(kafka) is { Length: > 0 })
{
    builder.AddKafkaConsumer<string?, byte[]>(kafka, consumer =>
    {
        consumer.Config.GroupId = "relay";
        consumer.Config.AutoOffsetReset = AutoOffsetReset.Earliest;
    });

    // Aspire's producer instrumentation writes traceparent and baggage, from Baggage.Current, on every produce.
    builder.AddKafkaProducer<string?, byte[]>(kafka);
    builder.Services.AddHostedService<Relay>();
}

var app = builder.Build();
app.UseLaminaRuntime();
app.MapLaminaEndpoints();
app.MapGet("/", () => app.Configuration["Greeting"] ?? string.Empty);
app.MapHealthChecks("/health");
await app.RunAsync().ConfigureAwait(false);
