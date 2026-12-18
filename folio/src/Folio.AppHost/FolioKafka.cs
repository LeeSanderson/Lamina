using Confluent.Kafka;
using Confluent.Kafka.Admin;

namespace Folio.AppHost;

internal static class FolioKafka
{
    private const int HostPort = 9092;

    private static readonly string[] Topics = ["folio.commerce.orders", "folio.fulfilment.shipments"];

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

    private static async Task CreateTopicsAsync(KafkaServerResource kafka, ResourceReadyEvent ready, CancellationToken ct)
    {
        var bootstrapServers = await kafka.ConnectionStringExpression.GetValueAsync(ct);
        using var admin = new AdminClientBuilder(new AdminClientConfig { BootstrapServers = bootstrapServers }).Build();
        var creating = admin.CreateTopicsAsync(Topics.Select(topic => new TopicSpecification { Name = topic, NumPartitions = 1, ReplicationFactor = 1 }));
        await creating.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (!TopicsAlreadyExisted(creating))
        {
            await creating;
        }
    }

    private static bool TopicsAlreadyExisted(Task creating) =>
        creating.Exception?.InnerException is CreateTopicsException exception
        && exception.Results.TrueForAll(result => result.Error.Code is ErrorCode.NoError or ErrorCode.TopicAlreadyExists);
}
