namespace Folio.Fulfilment.Acceptance.Dsl;

// A customer's email address is their alias at folio.test, so stub rules and journal queries keyed on it belong to one spec.
internal static class CustomerEmail
{
    internal static string For(string alias) => $"{alias}@folio.test";
}
