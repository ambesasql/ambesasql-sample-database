using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Encryption;

public sealed record EncryptedTablesRead(StatementOutcome Outcome, IReadOnlyList<EncryptedTable> Tables);
