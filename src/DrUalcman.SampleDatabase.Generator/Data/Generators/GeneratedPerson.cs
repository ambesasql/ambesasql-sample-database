namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>A customer or an employee, with what the tables after it need: its key, its e-mail and its club.</summary>
public sealed record GeneratedPerson(int Id, string Email, int? ClubId);
