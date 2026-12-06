using Folio.Commerce.Acceptance.Dsl;
using Lamina;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.Commerce.Acceptance.Drivers;

public static class OrderEvents
{
    // The probe reads through the suite's SutKafka, so the suite must also call AddKafka, probing folio.commerce.orders.
    public static LaminaBuilder AddOrderEventsProbe(this LaminaBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddScoped<IOrderEventsProbe, KafkaOrderEventsProbe>();
        return builder;
    }
}
