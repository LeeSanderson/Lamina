using Folio.Fulfilment.Acceptance.Dsl;
using Lamina;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.Fulfilment.Acceptance.Drivers;

public static class OrderEvents
{
    /// <summary>
    /// Registers the feed the Commerce DSL sends order events through. It publishes with the suite's <c>SutKafka</c>, so the
    /// suite must also call <c>AddKafka</c>, without probing <c>folio.commerce.orders</c>.
    /// </summary>
    public static LaminaBuilder AddOrderEventsFeed(this LaminaBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddScoped<IOrderEventsFeed, KafkaOrderEventsFeed>();
        return builder;
    }
}
