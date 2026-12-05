namespace Lamina.Dsl.Tests;

[ArrangementDsl]
public sealed class StockroomDsl(IShelf shelf, ICatalogue catalogue) : LaminaDsl
{
    public IShelf Shelf => shelf;

    public ICatalogue Catalogue => catalogue;
}
