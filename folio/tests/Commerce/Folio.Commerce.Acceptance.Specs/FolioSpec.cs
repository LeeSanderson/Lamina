using Folio.Commerce.Acceptance.Dsl;
using Lamina.XunitV3;

namespace Folio.Commerce.Acceptance.Specs;

public abstract class FolioSpec : LaminaSpec<FolioSuite>
{
    protected CatalogueDsl Catalogue => Dsl<CatalogueDsl>();

    protected ShoppingDsl Shopping => Dsl<ShoppingDsl>();

    protected PricingDsl Pricing => Dsl<PricingDsl>();

    protected PaymentProviderDsl PaymentProvider => Dsl<PaymentProviderDsl>();

    protected FulfilmentDsl Fulfilment => Dsl<FulfilmentDsl>();

    protected PublisherDsl Publisher => Dsl<PublisherDsl>();

    protected static BookBuilder ABook(string title) => new(title);
}
