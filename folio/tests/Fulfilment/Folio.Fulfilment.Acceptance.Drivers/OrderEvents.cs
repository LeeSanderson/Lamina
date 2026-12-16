using Folio.Fulfilment.Acceptance.Dsl;
using Lamina;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.Fulfilment.Acceptance.Drivers;

public static class OrderEvents
{
    public static LaminaBuilder AddOrderEventsFeed(this LaminaBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddScoped<IOrderEventsFeed, KafkaOrderEventsFeed>();
        return builder;
    }
}
