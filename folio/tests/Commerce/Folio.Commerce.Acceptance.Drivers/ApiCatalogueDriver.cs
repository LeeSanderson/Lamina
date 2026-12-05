using Folio.Commerce.Acceptance.Dsl;

namespace Folio.Commerce.Acceptance.Drivers;

internal sealed class ApiCatalogueDriver(WebBffClient bff) : ICatalogueDriver
{
    private string? _user;

    private string User => _user ?? throw new InvalidOperationException(
        "The catalogue driver has no one signed in to the Web BFF. Sign it in before acting.");

    public async Task SignInAsync(string user)
    {
        await bff.SignInAsync(user);
        _user = user;
    }

    public async Task<string> AddBookAsync(string title, string isbn, int stock, decimal price)
    {
        var added = await bff.PostAsync<BookAdded>(User, "api/staff/books", new AddBookRequest(title, isbn, price, stock));
        return added.Id.ToString();
    }

    public async Task<CatalogueBook> ReadBookAsync(string bookId)
    {
        var book = await bff.GetAsync<BookView>(User, $"api/books/{bookId}");
        return new CatalogueBook(book.Title, book.Price, book.AvailableQuantity);
    }

    private sealed record AddBookRequest(string Title, string Isbn, decimal Price, int Stock);

    private sealed record BookAdded(Guid Id);

    private sealed record BookView(Guid Id, string Title, decimal Price, int AvailableQuantity);
}
