namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

public sealed record GeneratedTournament(int Id, string Name, string Tier, DateOnly StartsOn, DateOnly EndsOn, decimal EntryFee,
    IReadOnlyList<WeightCategoryDefinition> Categories, bool Sponsored);