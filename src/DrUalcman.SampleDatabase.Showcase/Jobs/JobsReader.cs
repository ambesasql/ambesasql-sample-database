using System.Text.Json;
using AmbesaSql.Entities.Interfaces.SQL;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Jobs;

public static class JobsReader
{
    public static async Task<JobsRead> ReadJobsAsync(IAmbesaSqlDatabases engineDatabases, IReadOnlyList<string> databaseNames)
    {
        StatementOutcome outcome = await StatementRunner.RunShownAsync(engineDatabases, JobStatements.Jobs(databaseNames));
        List<ShowcaseJob> jobs = JsonRows.Of(outcome.RowsJson).Select(JobOf).ToList();
        JobsRead read = new JobsRead(outcome, jobs);
        return read;
    }

    public static async Task<JobRunsRead> ReadRunsAsync(IAmbesaSqlDatabases engineDatabases, string databaseName, string jobName)
    {
        StatementOutcome outcome = await StatementRunner.RunShownAsync(engineDatabases, JobStatements.RunsOf(databaseName, jobName));
        List<JobRun> runs = JsonRows.Of(outcome.RowsJson).Select(RunOf).ToList();
        JobRunsRead read = new JobRunsRead(outcome, runs);
        return read;
    }

    private static ShowcaseJob JobOf(JsonElement row)
    {
        ShowcaseJob job = new ShowcaseJob(
            JsonRows.TextOf(row, "JOB_CATALOG") ?? string.Empty,
            JsonRows.TextOf(row, "JOB_NAME") ?? string.Empty,
            JsonRows.TextOf(row, "SCHEDULE") ?? string.Empty,
            JsonRows.TextOf(row, "STATUS") ?? string.Empty,
            CatalogTime.Parse(JsonRows.TextOf(row, "NEXT_RUN")),
            CatalogTime.Parse(JsonRows.TextOf(row, "LAST_STARTED")),
            JsonRows.TextOf(row, "LAST_RESULT"),
            JsonRows.TextOf(row, "LAST_ERROR"),
            JsonRows.TextOf(row, "JOB_COMMENT"),
            JsonRows.TextOf(row, "JOB_DEFINITION"));
        return job;
    }

    private static JobRun RunOf(JsonElement row)
    {
        JobRun run = new JobRun(
            CatalogTime.Parse(JsonRows.TextOf(row, "STARTED_AT")),
            CatalogTime.Parse(JsonRows.TextOf(row, "ENDED_AT")),
            JsonRows.TextOf(row, "OUTCOME") ?? string.Empty,
            JsonRows.IntegerOf(row, "ATTEMPT"),
            JsonRows.IntegerOf(row, "ROWS_AFFECTED"),
            JsonRows.TextOf(row, "ERROR"));
        return run;
    }
}
