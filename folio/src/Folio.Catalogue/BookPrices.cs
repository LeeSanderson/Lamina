using Microsoft.EntityFrameworkCore;

namespace Folio.Catalogue;

internal sealed class BookPrices(CatalogueDbContext db, BookCache cache)
{
    internal async Task<bool> ChangeAsync(Guid bookId, decimal price, CancellationToken cancellationToken)
    {
        var changed = await db.Books
            .Where(b => b.Id == bookId)
            .ExecuteUpdateAsync(s => s.SetProperty(b => b.Price, price), cancellationToken);
        if (changed == 0)
        {
            return false;
        }

        await cache.RemoveAsync(bookId);
        return true;
    }

    internal async Task<bool> ChangeByIsbnAsync(string isbn, decimal price, CancellationToken cancellationToken)
    {
        var bookId = await db.Books.Where(b => b.Isbn == isbn).Select(b => b.Id).SingleOrDefaultAsync(cancellationToken);
        return bookId != Guid.Empty && await ChangeAsync(bookId, price, cancellationToken);
    }
}
