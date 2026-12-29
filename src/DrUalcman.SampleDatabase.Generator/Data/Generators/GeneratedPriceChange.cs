namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

public sealed record GeneratedPriceChange(DateTimeOffset ChangedAt, decimal OldPrice, decimal NewPrice);
