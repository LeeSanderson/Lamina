using Microsoft.EntityFrameworkCore;

namespace Folio.Catalogue;

internal static class BookEndpoints
{
    internal static void MapBookEndpoints(this IEndpointRouteBuilder app)
    {
        var books = app.MapGroup("/books");
        books.MapPost("/", AddBookAsync);
        books.MapGet("/{id:guid}", GetBookAsync);
        books.MapPut("/{id:guid}/price", SetPriceAsync);
    }

    private static async Task<IResult> AddBookAsync(AddBookRequest request, CatalogueDbContext db, CancellationToken cancellationToken)
    {
        if (request.IsInvalid)
        {
            return Results.ValidationProblem(
                new Dictionary<string, string[]>(StringComparer.Ordinal) { ["book"] = ["A book needs a title, an ISBN, a price of zero or more, and stock of zero or more."] });
        }

        if (await db.Books.AnyAsync(b => b.Isbn == request.Isbn, cancellationToken))
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "ISBN in use", detail: $"Another book has the ISBN {request.Isbn}.");
        }

        var book = new Book { Id = Guid.CreateVersion7(), Title = request.Title, Isbn = request.Isbn, Price = request.Price, OnHand = request.Stock };
        db.Books.Add(book);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created(new Uri($"/books/{book.Id}", UriKind.Relative), new BookAdded(book.Id));
    }

    private static async Task<IResult> GetBookAsync(Guid id, CatalogueDbContext db, BookCache cache, CancellationToken cancellationToken)
    {
        if (await cache.FreshAsync(id) is { } cached)
        {
            var stock = await db.Books.Where(b => b.Id == id).Select(b => new { Available = b.OnHand - b.Reserved }).SingleOrDefaultAsync(cancellationToken);
            return stock is null
                ? Results.NotFound()
                : Results.Ok(new BookView(id, cached.Title, cached.Price, stock.Available));
        }

        var book = await db.Books.AsNoTracking().SingleOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (book is null)
        {
            return Results.NotFound();
        }

        await cache.StoreAsync(book.Id, book.Title, book.Price);
        return Results.Ok(new BookView(book.Id, book.Title, book.Price, book.Available));
    }

    private static async Task<IResult> SetPriceAsync(Guid id, SetPriceRequest request, BookPrices prices, CancellationToken cancellationToken)
    {
        if (request.Price < 0)
        {
            return Results.ValidationProblem(
                new Dictionary<string, string[]>(StringComparer.Ordinal) { ["price"] = ["A price must be zero or more."] });
        }

        return await prices.ChangeAsync(id, request.Price, cancellationToken)
            ? Results.Ok(new BookPriced(id, request.Price))
            : Results.NotFound();
    }

    internal sealed record SetPriceRequest(decimal Price);

    internal sealed record BookPriced(Guid Id, decimal Price);

    internal sealed record AddBookRequest(string Title, string Isbn, decimal Price, int Stock)
    {
        internal bool IsInvalid => string.IsNullOrWhiteSpace(Title) || string.IsNullOrWhiteSpace(Isbn) || Price < 0 || Stock < 0;
    }

    internal sealed record BookAdded(Guid Id);

    internal sealed record BookView(Guid Id, string Title, decimal Price, int AvailableQuantity);
}
