using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using Folio.Events;
using Folio.ServiceDefaults;
using Lamina.Runtime.Kafka;

namespace Folio.Fulfilment;

// Hears Commerce's completed orders (group fulfilment) and hands each to the intake in the test context its record carried. An
// offset is stored only once the intake has taken the order, so a failure retries the same record and nothing is lost.
internal sealed partial class OrderCompletedConsumer(
    IConsumer<string, byte[]> consumer,
    IServiceScopeFactory scopes,
    BackOff backOff,
    TimeProvider time,
    ILogger<OrderCompletedConsumer> logger) : BackgroundService
{
    internal const string GroupId = "fulfilment";

    private const string OrderCompletedType = nameof(OrderCompleted);

    // Consume blocks its thread, so the loop gets one of its own.
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.Factory.StartNew(() => ConsumeAsync(stoppingToken), stoppingToken, TaskCreationOptions.LongRunning, TaskScheduler.Default).Unwrap();

    private async Task ConsumeAsync(CancellationToken stoppingToken)
    {
        consumer.Subscribe(FolioTopics.CommerceOrders);
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var result = consumer.Consume(stoppingToken);
                await HandleUntilTakenAsync(result, stoppingToken);
                consumer.StoreOffset(result);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            consumer.Close();
        }
    }

    private async Task HandleUntilTakenAsync(ConsumeResult<string, byte[]> result, CancellationToken stoppingToken)
    {
        var attempt = 0;
        var taken = false;
        while (!taken)
        {
            attempt++;
            try
            {
                await HandleAsync(result.Message, stoppingToken);
                taken = true;
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                var wait = backOff.After(attempt);
                LogHandlingFailed(exception, result.TopicPartitionOffset.ToString(), wait);
                await Task.Delay(wait, time, stoppingToken);
            }
        }
    }

    private async Task HandleAsync(Message<string, byte[]> message, CancellationToken stoppingToken)
    {
        using var context = message.Headers.RestoreLaminaContext();
        if (!IsOrderCompleted(message.Headers))
        {
            return;
        }

        OrderCompleted? order;
        try
        {
            order = JsonSerializer.Deserialize<OrderCompleted>(message.Value, FolioJson.Options);
        }
        catch (JsonException exception)
        {
            LogUnreadable(exception, message.Key);
            return;
        }

        if (order is null)
        {
            LogUnreadable(exception: null, message.Key);
            return;
        }

        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ShipmentIntake>().ReceiveAsync(order, stoppingToken);
    }

    private static bool IsOrderCompleted(Headers headers) =>
        headers.TryGetLastBytes(FolioHeaders.EventType, out var type)
        && string.Equals(Encoding.UTF8.GetString(type), OrderCompletedType, StringComparison.Ordinal);

    [LoggerMessage(Level = LogLevel.Error, Message = "Taking the order at {Offset} failed; trying again in {Wait}.")]
    private partial void LogHandlingFailed(Exception exception, string offset, TimeSpan wait);

    [LoggerMessage(Level = LogLevel.Error, Message = "The OrderCompleted record for key {Key} isn't readable, so it's skipped.")]
    private partial void LogUnreadable(Exception? exception, string key);
}

internal static class OrderCompletedRegistration
{
    internal static void AddOrderCompletedConsumer(this IHostApplicationBuilder builder)
    {
        builder.AddKafkaConsumer<string, byte[]>("kafka", consumer =>
        {
            consumer.Config.GroupId = OrderCompletedConsumer.GroupId;
            consumer.Config.AutoOffsetReset = AutoOffsetReset.Earliest;
            consumer.Config.EnableAutoOffsetStore = false;
        });
        builder.Services.AddHostedService<OrderCompletedConsumer>();
    }
}
