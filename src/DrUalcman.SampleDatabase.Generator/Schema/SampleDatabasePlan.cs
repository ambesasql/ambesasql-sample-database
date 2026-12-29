namespace DrUalcman.SampleDatabase.Generator.Schema;

/// <summary>
/// One database of an edition and the parts of the model it holds, in the order their scripts and data go in; and its password, when it has
/// a key for its encrypted tables.
/// </summary>
public sealed record SampleDatabasePlan(string DatabaseName, IReadOnlyList<SchemaPart> SchemaParts, string? Password = null);
