namespace DrUalcman.SampleDatabase.Showcase.Statements;

public sealed record StatementOutcome(ShownStatement Statement, bool Succeeded, bool Cancelled, string Message, TimeSpan Elapsed, string? RowsJson)
{
    public const string WARNING_MARK = "Warning:";

    public bool HasWarning => Message.Contains(WARNING_MARK, StringComparison.Ordinal);
}
