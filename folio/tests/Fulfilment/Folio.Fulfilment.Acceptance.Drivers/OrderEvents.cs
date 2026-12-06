using Folio.Fulfilment.Acceptance.Dsl;
using Lamina;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.Fulfilment.Acceptance.Drivers;

public static class OrderEvents
{
    // The feed publishes through the suite's SutKafka, so the suite must also call AddKafka, without probing folio.commerce.orders.
    public static LaminaBuilder AddOrderEventsFeed(this LaminaBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddScoped<IOrderEventsFeed, KafkaOrderEventsFeed>();
        return builder;
    }
}
