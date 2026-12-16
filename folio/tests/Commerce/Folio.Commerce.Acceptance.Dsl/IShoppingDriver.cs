namespace Folio.Commerce.Acceptance.Dsl;

public interface IShoppingDriver
{
    Task SignInAsync(string user);

    Task<string> PlaceOrderAsync(string bookId, int quantity, string cardToken);

    Task<PlacedOrder> ReadOrderAsync(string orderId);

    // The price a customer sees for the book.
    Task<decimal> ReadPriceAsync(string bookId);
}
