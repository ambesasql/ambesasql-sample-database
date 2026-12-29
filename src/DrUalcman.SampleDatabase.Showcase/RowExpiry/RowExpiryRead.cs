using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.RowExpiry;

public sealed record RowExpiryRead(IReadOnlyList<StatementOutcome> Outcomes, IReadOnlyList<TableWithExpiry> Tables);
