namespace Folio.Commerce.Acceptance.Dsl;

// Later calls on any driver act as the signed-in user.
public interface IShoppingDriver
{
    // Signs in through the real sign-in flow; the identity provider must already expect the user.
    Task SignInAsync(string user);

    Task<string> PlaceOrderAsync(string bookId, int quantity, string cardToken);

    Task<PlacedOrder> ReadOrderAsync(string orderId);

    // The price the customer is shown now, read afresh on every call.
    Task<decimal> ReadPriceAsync(string bookId);
}
