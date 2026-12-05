using Lamina;

namespace Folio.Fulfilment.Acceptance.Dsl;

internal static class FulfilmentKeys
{
    internal static Key<string> Order(string customer) => new($"order:{customer}");

    internal static Key<string> TrackingReference(string customer) => new($"tracking-reference:{customer}");
}
