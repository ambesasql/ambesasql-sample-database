using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Activity;

public sealed record ReadAndItsRows(StatementOutcome Outcome)
{
    public string IndentedRows => Outcome.Succeeded ? JsonRows.Indented(Outcome.RowsJson) : string.Empty;

    public bool HasRows => IndentedRows.Length > 0;
}
