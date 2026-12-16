namespace Folio.Commerce.Acceptance.Dsl;

public interface ICatalogueDriver
{
    Task SignInAsync(string user);

    Task<string> AddBookAsync(string title, string isbn, int stock, decimal price);

    Task<CatalogueBook> ReadBookAsync(string bookId);
}
