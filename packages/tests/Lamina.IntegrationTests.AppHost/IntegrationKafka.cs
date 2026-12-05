using Confluent.Kafka;
using Confluent.Kafka.Admin;

namespace Lamina.IntegrationTests.AppHost;

internal static class IntegrationKafka
{
    // The topics the Kafka integration tests use, created before anything that waits for the broker starts.
    private static readonly string[] Topics = ["probe.events", "suite.out", "relay.in", "relay.out"];

    // apache/kafka ignores its built-in KRaft defaults once any KAFKA_ variable is set, and Aspire's AddKafka sets the listeners,
    // so the node settings go here too (docs/spikes/skeleton.md). Auto-create stays on: Aspire's health check produces to its own
    // topic. Only a produce creates a topic, never the probe's metadata request, so a missing probed topic stays missing.
    internal static IResourceBuilder<KafkaServerResource> AddIntegrationKafka(this IDistributedApplicationBuilder builder) =>
        builder.AddKafka("kafka")
            .WithImage("apache/kafka", "4.4.0")
            .WithEnvironment("KAFKA_NODE_ID", "1")
            .WithEnvironment("KAFKA_PROCESS_ROLES", "broker,controller")
            .WithEnvironment("KAFKA_CONTROLLER_QUORUM_VOTERS", "1@localhost:29093")
            .WithEnvironment("KAFKA_CONTROLLER_LISTENER_NAMES", "CONTROLLER")
            .WithEnvironment("KAFKA_INTER_BROKER_LISTENER_NAME", "PLAINTEXT")
            .WithEnvironment("KAFKA_OFFSETS_TOPIC_REPLICATION_FACTOR", "1")
            .WithEnvironment("KAFKA_TRANSACTION_STATE_LOG_REPLICATION_FACTOR", "1")
            .WithEnvironment("KAFKA_TRANSACTION_STATE_LOG_MIN_ISR", "1")
            .WithEnvironment("KAFKA_SHARE_COORDINATOR_STATE_TOPIC_REPLICATION_FACTOR", "1")
            .WithEnvironment("KAFKA_SHARE_COORDINATOR_STATE_TOPIC_MIN_ISR", "1")
            .WithEnvironment("KAFKA_GROUP_INITIAL_REBALANCE_DELAY_MS", "0")
            .OnResourceReady(CreateTopicsAsync);

    private static async Task CreateTopicsAsync(KafkaServerResource kafka, ResourceReadyEvent ready, CancellationToken ct)
    {
        var bootstrapServers = await kafka.ConnectionStringExpression.GetValueAsync(ct).ConfigureAwait(false);
        using var admin = new AdminClientBuilder(new AdminClientConfig { BootstrapServers = bootstrapServers }).Build();
        await admin.CreateTopicsAsync(Topics.Select(topic => new TopicSpecification { Name = topic, NumPartitions = 1, ReplicationFactor = 1 })).ConfigureAwait(false);
    }
}
