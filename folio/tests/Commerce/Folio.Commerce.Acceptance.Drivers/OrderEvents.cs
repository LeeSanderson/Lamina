using Folio.Commerce.Acceptance.Dsl;
using Lamina;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.Commerce.Acceptance.Drivers;

public static class OrderEvents
{
    /// <summary>
    /// Registers the probe the external-party DSLs hear Commerce's order events through. It reads them with the suite's
    /// <c>SutKafka</c>, so the suite must also call <c>AddKafka</c>, probing <c>folio.commerce.orders</c>.
    /// </summary>
    public static LaminaBuilder AddOrderEventsProbe(this LaminaBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddScoped<IOrderEventsProbe, KafkaOrderEventsProbe>();
        return builder;
    }
}
