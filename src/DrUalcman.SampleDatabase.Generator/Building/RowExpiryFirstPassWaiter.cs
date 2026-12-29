using System.Text.Json;

namespace DrUalcman.SampleDatabase.Generator.Building;

/// <summary>
/// Waits, after the automation of a database, until the first pass of each of its row expiries has ended: a new TTL passes at once, and the
/// one of a big history keeps the database busy for a long time, so the next database, the measures and the copy wait for it. The pass has
/// to end OK and move or delete every expired row. A database without row expiry does not wait.
/// </summary>
public sealed class RowExpiryFirstPassWaiter(SqlScriptRunner runner)
{
    private static readonly TimeSpan Round = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan Patience = TimeSpan.FromHours(3);

    public async Task WaitAsync(string databaseName)
    {
        HashSet<string> expiringTables = await JobNamesAsync(databaseName,
            $"SELECT JOB_NAME FROM INFORMATION_SCHEMA.JOBS WHERE JOB_TYPE = 'TTL' AND JOB_CATALOG = '{databaseName}'");
        DateTime giveUpAt = DateTime.UtcNow + Patience;
        bool everyPassEnded = expiringTables.Count == 0;
        while (!everyPassEnded && DateTime.UtcNow < giveUpAt)
        {
            await Task.Delay(Round);
            HashSet<string> passedTables = await JobNamesAsync(databaseName,
                $"SELECT JOB_NAME FROM INFORMATION_SCHEMA.JOB_RUNS WHERE JOB_TYPE = 'TTL' AND JOB_CATALOG = '{databaseName}'");
            everyPassEnded = expiringTables.IsSubsetOf(passedTables);
        }
        if (!everyPassEnded)
        {
            throw new GeneratorCheckException($"{databaseName}: the first pass of its row expiries did not end in {Patience.TotalHours} hours.");
        }
        string failedPassesJson = await runner.QueryRowsJsonAsync(
            $"USE {databaseName}; SELECT JOB_NAME, OUTCOME, SKIPPED_ROWS, ERROR FROM INFORMATION_SCHEMA.JOB_RUNS " +
            $"WHERE JOB_TYPE = 'TTL' AND JOB_CATALOG = '{databaseName}' AND (OUTCOME <> 'OK' OR SKIPPED_ROWS > 0)",
            $"Reading the passes of the row expiries of {databaseName}");
        using JsonDocument failedPasses = JsonDocument.Parse(failedPassesJson);
        if (failedPasses.RootElement.GetArrayLength() > 0)
        {
            throw new GeneratorCheckException($"{databaseName}: a pass of its row expiries did not end well: {failedPasses.RootElement}");
        }
    }

    private async Task<HashSet<string>> JobNamesAsync(string databaseName, string query)
    {
        string rowsJson = await runner.QueryRowsJsonAsync($"USE {databaseName}; {query}", $"Reading the row expiries of {databaseName}");
        using JsonDocument rows = JsonDocument.Parse(rowsJson);
        HashSet<string> jobNames = rows.RootElement.EnumerateArray()
            .Select(row => row.GetProperty("JOB_NAME").GetString()!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return jobNames;
    }
}
