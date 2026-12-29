namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

public sealed record GeneratedPromotion(int Id, int DiscountPercent, DateOnly ValidFrom, DateOnly ValidTo, IReadOnlySet<int> ProductIds);