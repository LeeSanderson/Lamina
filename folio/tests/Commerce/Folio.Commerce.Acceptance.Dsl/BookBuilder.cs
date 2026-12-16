namespace Folio.Commerce.Acceptance.Dsl;

public sealed class BookBuilder(string title)
{
    public string Title { get; } = title;

    public string Isbn { get; } = $"isbn-{title}";

    public int Stock { get; private set; } = 10;

    public decimal Price { get; private set; } = 9.99m;

    public BookBuilder WithStock(int stock)
    {
        Stock = stock;
        return this;
    }

    public BookBuilder WithPrice(decimal price)
    {
        Price = price;
        return this;
    }
}
