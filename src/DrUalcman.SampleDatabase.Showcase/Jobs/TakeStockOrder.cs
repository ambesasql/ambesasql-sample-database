using DrUalcman.SampleDatabase.Showcase.Activity;

namespace DrUalcman.SampleDatabase.Showcase.Jobs;

public sealed record TakeStockOrder(SimulatorActionResult Order, DateTimeOffset PlacedAt, long? StockBefore)
{
    public SimulatedOrderLine? Line => Order.PlacedLine;
}
