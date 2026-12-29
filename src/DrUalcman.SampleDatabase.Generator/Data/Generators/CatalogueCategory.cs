namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>
/// A category of the catalogue. A top category only groups others; a leaf category also says how its products are made: the start of their
/// Sku, what they are called, their prices, sizes, colours, materials and weights, their tags and how many are approved for competition.
/// </summary>
public sealed record CatalogueCategory(string Name, string Slug, string? ParentSlug)
{
    public int Id { get; init; }

    public int TopCategoryPosition { get; init; }

    public string? SkuCode { get; init; }

    public string ProductNoun { get; init; } = "";

    public decimal MinimumPrice { get; init; }

    public decimal MaximumPrice { get; init; }

    public IReadOnlyList<string> Sizes { get; init; } = [];

    public IReadOnlyList<string> Colors { get; init; } = [];

    public IReadOnlyList<string> Materials { get; init; } = [];

    public int MinimumWeightGrams { get; init; }

    public int MaximumWeightGrams { get; init; }

    public IReadOnlyList<string> Tags { get; init; } = [];

    public double CompetitionApprovedChance { get; init; }

    public int? MinimumFabricGsm { get; init; }

    public int? MaximumFabricGsm { get; init; }

    public bool IsLeaf => SkuCode is not null;
}
