using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Jobs;

public sealed record JobsRead(StatementOutcome Outcome, IReadOnlyList<ShowcaseJob> Jobs);
