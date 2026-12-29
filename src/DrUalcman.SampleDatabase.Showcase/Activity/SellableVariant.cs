namespace DrUalcman.SampleDatabase.Showcase.Activity;

public sealed record SellableVariant(long VariantId, string Sku, decimal UnitPrice, long? StockQuantity, long? MinimumQuantity)
{
    public bool CanBeSold(int quantity)
    {
        bool canBeSold = StockQuantity is null || StockQuantity >= quantity;
        return canBeSold;
    }

    public int? QuantityThatLeavesItBelowItsMinimum()
    {
        int? quantity = null;
        if (StockQuantity is long stockQuantity && MinimumQuantity is long minimumQuantity && minimumQuantity > 0 && stockQuantity >= minimumQuantity)
        {
            quantity = (int)(stockQuantity - minimumQuantity + 1);
        }
        return quantity;
    }
}
