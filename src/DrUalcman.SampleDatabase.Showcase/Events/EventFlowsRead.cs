using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Events;

public sealed record EventFlowsRead(IReadOnlyList<StatementOutcome> Outcomes, IReadOnlyList<EventFlow> Flows)
{
    public bool Succeeded => Outcomes.All(outcome => outcome.Succeeded);
}
