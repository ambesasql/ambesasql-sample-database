using DrUalcman.SampleDatabase.Showcase.Copies;

namespace DrUalcman.SampleDatabase.Showcase.Activity;

public static class StockMovementExplanation
{
    public static string For(SampleCopyEdition edition)
    {
        string explanation = edition switch
        {
            SampleCopyEdition.Community =>
                "In Community the shop and the warehouse are one database: the trigger OrderLines_take_stock took the units of each line from VLC in " +
                "the same INSERT, and Stock_low sends low_stock when a quantity falls below its minimum.",
            SampleCopyEdition.Remanso =>
                "In Remanso a trigger only reaches its own database: the job TakeStock takes the units of the new orders from Warehouse.Stock every " +
                "five minutes, so the stock below is still the one before this order until it runs, and low_stock arrives then. The page Jobs " +
                "counts down to its next run.",
            _ =>
                "From Marea the order sends the event OrderPlaced, and the link ReserveStock of Warehouse reserves its units a moment later, so " +
                "low_stock arrives when the event is done."
        };
        return explanation;
    }
}
