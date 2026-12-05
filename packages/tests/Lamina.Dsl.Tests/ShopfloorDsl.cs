namespace Lamina.Dsl.Tests;

public sealed class ShopfloorDsl(IShelf shelf) : LaminaDsl
{
    public IShelf Shelf => shelf;
}
