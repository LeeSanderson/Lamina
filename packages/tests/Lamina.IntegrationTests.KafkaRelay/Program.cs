using Confluent.Kafka;
using Lamina.IntegrationTests.KafkaRelay;
using Lamina.Runtime;

var builder = Host.CreateApplicationBuilder(args);
builder.AddKafkaConsumer<string?, byte[]>("kafka", consumer =>
{
    consumer.Config.GroupId = "relay";
    consumer.Config.AutoOffsetReset = AutoOffsetReset.Earliest;
});

// Aspire's producer instrumentation writes traceparent and baggage, from Baggage.Current, on every produce.
builder.AddKafkaProducer<string?, byte[]>("kafka");
builder.AddLaminaRuntime();
builder.Services.AddHostedService<Relay>();

await builder.Build().RunAsync().ConfigureAwait(false);
