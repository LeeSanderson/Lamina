namespace Folio.Events;

// Every topic has one partition and is keyed by order ID, so one order's events stay in order.
public static class FolioTopics
{
    public static string CommerceOrders => "folio.commerce.orders";

    public static string FulfilmentShipments => "folio.fulfilment.shipments";
}
