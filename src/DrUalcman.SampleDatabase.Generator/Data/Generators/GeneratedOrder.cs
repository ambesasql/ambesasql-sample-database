namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>An order with what the shipments, invoices, returns, surveys and reviews need.</summary>
public sealed record GeneratedOrder(int Id, int OrderNumber, GeneratedCustomer Customer, string Channel, string Status, DateTimeOffset PlacedAt,
    GeneratedDeliveryZone? DeliveryZone, decimal ShippingCost, IReadOnlyList<GeneratedOrderLine> Lines, bool HasReturn, GeneratedShop? Shop)
{
    public decimal Total => Lines.Sum(line => line.LineTotal) + ShippingCost;

    public bool IsShipped => Channel != "shop" && (Status == "shipped" || Status == "delivered" || Status == "returned");

    public DateTimeOffset ShippedAt => PlacedAt.AddHours(20);

    public DateTimeOffset? DeliveredAt => Status == "delivered" || Status == "returned" ? ShippedAt.AddDays(DeliveryZone?.DeliveryDays ?? 0).AddHours(2) : null;
}