namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>
/// A product of the catalogue with the changes of its price, oldest first: the price of an order line is the one the product had on the day
/// of the order, and the last change ends at the price the product has now.
/// </summary>
public sealed class GeneratedProduct(int id, string sku, string name, CatalogueCategory category, decimal price, int weightGrams, DateTimeOffset createdAt,
    bool discontinued)
{
    private readonly List<GeneratedPriceChange> PriceChangesOldestFirst = new List<GeneratedPriceChange>();

    public int Id { get; } = id;

    public string Sku { get; } = sku;

    public string Name { get; } = name;

    public CatalogueCategory Category { get; } = category;

    public decimal Price { get; } = price;

    public int WeightGrams { get; } = weightGrams;

    public DateTimeOffset CreatedAt { get; } = createdAt;

    public bool Discontinued { get; } = discontinued;

    public IReadOnlyList<GeneratedPriceChange> PriceChanges => PriceChangesOldestFirst;

    public void AddPriceChangesOldestFirst(IEnumerable<GeneratedPriceChange> priceChanges)
    {
        PriceChangesOldestFirst.AddRange(priceChanges);
    }

    public decimal PriceOn(DateTimeOffset instant)
    {
        decimal priceOnThatInstant = PriceChangesOldestFirst.Count == 0 ? Price : PriceChangesOldestFirst[0].OldPrice;
        foreach (GeneratedPriceChange priceChange in PriceChangesOldestFirst)
        {
            if (priceChange.ChangedAt <= instant)
            {
                priceOnThatInstant = priceChange.NewPrice;
            }
        }
        return priceOnThatInstant;
    }
}
