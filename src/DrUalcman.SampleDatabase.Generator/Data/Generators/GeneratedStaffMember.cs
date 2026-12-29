namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>An employee with what the payrolls and the bank accounts of Pleamar need: the name and the day they were hired.</summary>
public sealed record GeneratedStaffMember(int Id, string FullName, DateOnly HiredOn);
