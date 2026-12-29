namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>A line of an order, with its total calculated as the generated column LineTotal calculates it.</summary>
public sealed record GeneratedOrderLine(int Id, GeneratedVariant Variant, int Quantity, decimal UnitPrice, int DiscountPercent)
{
    public decimal LineTotal => Math.Round(Quantity * UnitPrice * (100 - DiscountPercent) / 100, 2, MidpointRounding.AwayFromZero);
}