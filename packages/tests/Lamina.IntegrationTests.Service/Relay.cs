using Confluent.Kafka;
using Lamina.Runtime.Kafka;

namespace Lamina.IntegrationTests.Service;

internal sealed class Relay(IConsumer<string?, byte[]> consumer, IProducer<string?, byte[]> producer) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.Factory.StartNew(() => RelayAsync(stoppingToken), stoppingToken, TaskCreationOptions.LongRunning, TaskScheduler.Default).Unwrap();

    private async Task RelayAsync(CancellationToken stoppingToken)
    {
        consumer.Subscribe("relay.in");
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var result = consumer.Consume(stoppingToken);
                using var restored = result.Message.Headers.RestoreLaminaContext();
                await producer.ProduceAsync("relay.out", new Message<string?, byte[]> { Key = result.Message.Key, Value = result.Message.Value }, stoppingToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            consumer.Close();
        }
    }
}
