using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.TwoServers;

public sealed record HeadquartersRead(IReadOnlyList<StatementOutcome> Outcomes, IReadOnlyList<HeadquartersTable> Tables, IReadOnlyList<HeadquartersLink> Links)
{
    public bool IsHeadquartersOfTheCopy =>
        Tables.Any(table => table.Name == TwoServersStatements.DAILY_SALES_TABLE) &&
        Tables.Any(table => table.Name == TwoServersStatements.ENTRY_SUMMARIES_TABLE);
}
