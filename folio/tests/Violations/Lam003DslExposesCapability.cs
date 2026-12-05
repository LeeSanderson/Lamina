using Lamina.Dsl;

namespace Folio.Violations;

public interface IShoppingDriver
{
    Task PlaceOrderAsync(string title);
}

public sealed class Lam003DslExposesCapability(IShoppingDriver driver) : LaminaDsl
{
    public IShoppingDriver Driver => driver;
}