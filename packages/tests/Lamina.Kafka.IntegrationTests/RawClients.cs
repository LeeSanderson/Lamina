using System.Text;
using Confluent.Kafka;

namespace Lamina.Kafka.IntegrationTests;

// Plain Confluent.Kafka clients, standing in for a SUT's producers and consumers.
internal static class RawClients
{
    public static IProducer<string?, byte[]> Producer(string bootstrapServers) =>
        new ProducerBuilder<string?, byte[]>(new ProducerConfig { BootstrapServers = bootstrapServers, Acks = Acks.All }).Build();

    public static Task ProduceAsync(this IProducer<string?, byte[]> producer, string topic, string key, string json, string? testId) =>
        producer.ProduceAsync(topic, Message(key, json, testId), TestContext.Current.CancellationToken);

    public static Message<string?, byte[]> Message(string key, string json, string? testId)
    {
        var message = new Message<string?, byte[]> { Key = key, Value = Encoding.UTF8.GetBytes(json), Headers = [] };
        if (testId is not null)
        {
            message.Headers.Add("baggage", Encoding.UTF8.GetBytes($"lamina.test={testId}"));
        }

        return message;
    }

    public static IConsumer<string?, byte[]> ConsumerFromStart(string bootstrapServers, string topic)
    {
        var consumer = new ConsumerBuilder<string?, byte[]>(new ConsumerConfig
        {
            BootstrapServers = bootstrapServers,
            GroupId = $"test-{Guid.NewGuid():N}",
            EnableAutoCommit = false,
            AutoOffsetReset = AutoOffsetReset.Earliest,
        }).Build();
        consumer.Assign(new TopicPartitionOffset(topic, new Partition(0), Offset.Beginning));
        return consumer;
    }

    public static string Text(this Headers headers, string key) =>
        headers.TryGetLastBytes(key, out var value) ? Encoding.UTF8.GetString(value) : throw new KeyNotFoundException(key);
}
