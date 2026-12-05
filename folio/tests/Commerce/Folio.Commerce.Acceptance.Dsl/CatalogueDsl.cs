using System.Diagnostics.CodeAnalysis;
using Lamina;
using Lamina.Dsl;
using Shouldly;

namespace Folio.Commerce.Acceptance.Dsl;

// Catalogue setup, and checks the spec's channel needn't make. Pinned to the default channel, it acts as the spec's
// arranging user, a staff member who signs in on the first call and never replaces the spec's actor.
[ArrangementDsl]
[SuppressMessage("Minor Code Smell", "S4261:Methods should be named according to their synchronicities", Justification = "DSL methods read as domain language in specs.")]
public sealed class CatalogueDsl(ICatalogueDriver driver, IdentityStub identity) : LaminaDsl
{
    private const string Arranger = "arranger";
    private const string StaffRole = "staff";

    private bool _arrangerSignedIn;

    public Task AddBook(string title) => AddBook(new BookBuilder(title));

    public Task AddBook(BookBuilder book)
    {
        ArgumentNullException.ThrowIfNull(book);
        return AddBookCore(book);
    }

    public async Task ConfirmInStock(string title, int availableQuantity)
    {
        var bookId = Recall(CommerceKeys.BookId(title));
        await SignInArranger();

        await Eventually.Until(
            () => driver.ReadBookAsync(bookId),
            book =>
            {
                book.Title.ShouldBe(Alias(title));
                book.AvailableQuantity.ShouldBe(availableQuantity);
            },
            TimeSpan.FromSeconds(5),
            $"{title} should have {availableQuantity} in stock");
    }

    private async Task AddBookCore(BookBuilder book)
    {
        await SignInArranger();
        var isbn = Alias(book.Isbn);
        var bookId = await driver.AddBookAsync(Alias(book.Title), isbn, book.Stock, book.Price);
        Remember(CommerceKeys.BookId(book.Title), bookId);
        Remember(CommerceKeys.Isbn(book.Title), isbn);
    }

    private async Task SignInArranger()
    {
        if (_arrangerSignedIn)
        {
            return;
        }

        var arranger = Alias(Arranger);
        await identity.WillSignIn(arranger, [StaffRole]);
        await driver.SignInAsync(arranger);
        _arrangerSignedIn = true;
    }
}
