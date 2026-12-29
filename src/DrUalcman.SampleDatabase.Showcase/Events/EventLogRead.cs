using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Events;

public sealed record EventLogRead(IReadOnlyList<StatementOutcome> Outcomes, IReadOnlyList<EventLogEntry> Entries)
{
    public bool Succeeded => Outcomes.All(outcome => outcome.Succeeded);
}
