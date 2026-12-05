using Confluent.Kafka;
using Confluent.Kafka.Admin;

namespace Folio.AppHost;

internal static class FolioKafka
{
    // Pinned so the suites' committed Deployed settings can name it (Plan.md §7.1).
    private const int HostPort = 9092;

    // The topics, created before any service that waits for the broker starts. Literal names, not Folio.Events: the acceptance
    // suites reference this AppHost, and they must never see Folio.Events. One partition each, keyed by order ID.
    private static readonly string[] Topics = ["folio.commerce.orders", "folio.fulfilment.shipments"];

    // apache/kafka ignores its built-in KRaft defaults once any KAFKA_ variable is set, and Aspire's AddKafka sets the listeners,
    // so the node settings go here too (docs/spikes/skeleton.md). Auto-create stays on, since Aspire's health check produces to its
    // own topic, but only a produce creates a topic, so the explicit creation below is what every service relies on. Swapping the
    // broker image is a one-line edit here.
    internal static IResourceBuilder<KafkaServerResource> AddFolioKafka(this IDistributedApplicationBuilder builder, string name) =>
        builder.AddKafka(name, HostPort)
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

    // Aspire runs this before a resource that waits for the broker starts, so every service finds its topics.
    private static async Task CreateTopicsAsync(KafkaServerResource kafka, ResourceReadyEvent ready, CancellationToken ct)
    {
        var bootstrapServers = await kafka.ConnectionStringExpression.GetValueAsync(ct);
        using var admin = new AdminClientBuilder(new AdminClientConfig { BootstrapServers = bootstrapServers }).Build();
        try
        {
            await admin.CreateTopicsAsync(Topics.Select(topic => new TopicSpecification { Name = topic, NumPartitions = 1, ReplicationFactor = 1 }));
        }
        catch (CreateTopicsException exception) when (exception.Results.TrueForAll(result => result.Error.Code is ErrorCode.NoError or ErrorCode.TopicAlreadyExists))
        {
            // A persistent broker, or a restart of the resource, already has them.
        }
    }
}
