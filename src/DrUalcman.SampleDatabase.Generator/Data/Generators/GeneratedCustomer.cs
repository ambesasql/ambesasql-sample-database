namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>A customer with what the sales and the tournaments need: when they arrived, where they live and what they weigh.</summary>
public sealed record GeneratedCustomer(int Id, int? ClubId, DateTimeOffset CreatedAt, GeneratedAddress Address, string Gender, DateOnly BirthDate,
    decimal WeightKg, string Belt);
