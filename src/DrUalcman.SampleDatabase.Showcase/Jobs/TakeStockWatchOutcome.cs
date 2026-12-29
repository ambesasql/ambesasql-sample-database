namespace DrUalcman.SampleDatabase.Showcase.Jobs;

public sealed record TakeStockWatchOutcome(TakeStockOrder Order, JobRun? Run, long? StockAfter)
{
    public bool TookTheStock => Run is not null && Run.Succeeded && Order.StockBefore is long before && Order.Line is not null
        && StockAfter == Math.Max(0, before - Order.Line.Quantity);
}
