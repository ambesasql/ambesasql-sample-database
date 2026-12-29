namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>An entry of an athlete in a tournament, with what the bouts, the medical checks and the summaries of Headquarters need.</summary>
public sealed record GeneratedEntry(int Id, int CategoryId, string CategoryCode, GeneratedTournament Tournament, GeneratedCustomer Athlete,
    DateTimeOffset EnteredAt);
