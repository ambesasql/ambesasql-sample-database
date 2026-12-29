using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.RowExpiry;

public sealed record RowExpiryPassesRead(StatementOutcome Outcome, IReadOnlyList<RowExpiryPass> Passes);
