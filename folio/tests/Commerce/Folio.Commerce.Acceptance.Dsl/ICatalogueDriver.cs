namespace Folio.Commerce.Acceptance.Dsl;

// Acts as the user it signed in, in a session of its own, so it never changes who the spec's other drivers act as.
public interface ICatalogueDriver
{
    // Signs in through the real sign-in flow; the identity provider must already expect the user.
    Task SignInAsync(string user);

    Task<string> AddBookAsync(string title, string isbn, int stock, decimal price);

    Task<CatalogueBook> ReadBookAsync(string bookId);
}
