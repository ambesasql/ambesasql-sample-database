using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Jobs;

public sealed record JobRunsRead(StatementOutcome Outcome, IReadOnlyList<JobRun> Runs);
