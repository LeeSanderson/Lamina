using Folio.Fulfilment.Acceptance.Dsl;
using Lamina.XunitV3;

namespace Folio.Fulfilment.Acceptance.Specs;

public abstract class FulfilmentSpec : LaminaSpec<FulfilmentSuite>
{
    protected CommerceDsl Commerce => Dsl<CommerceDsl>();

    protected ShipmentsDsl Shipments => Dsl<ShipmentsDsl>();

    protected CarrierDsl Carrier => Dsl<CarrierDsl>();

    protected EmailDsl Email => Dsl<EmailDsl>();
}
