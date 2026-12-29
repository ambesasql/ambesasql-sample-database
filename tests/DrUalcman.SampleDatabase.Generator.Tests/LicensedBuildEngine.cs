using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using AmbesaSql.Entities.Interfaces.SQL;
using AmbesaSql.Entities.Sql;
using DrUalcman.SampleDatabase.Generator.Building;
using Microsoft.Extensions.DependencyInjection;

namespace DrUalcman.SampleDatabase.Generator.Tests;

/// <summary>
/// What the tests of a paid edition do on its small build: run scripts, read rows, run each job once and restore the copies.
/// </summary>
public sealed class LicensedBuildEngine(LicensedSmallBuildFixture build)
{
    public const string BACKUP_FOLDER_OF_THE_SCRIPTS = @"C:\Backups";
    private const string FIRST_RUN_SUFFIX = "FirstRun";
    private const string EVENT_ARRIVES_LATER_MARKER = "-- A second later";
    private static readonly TimeSpan FirstRunWait = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan EventWait = TimeSpan.FromMinutes(1);

    public async Task<Dictionary<string, string>> StatusOfEveryUserJobAsync(IEnumerable<string> databaseNames)
    {
        Dictionary<string, string> statusOfEachJob = [];
        foreach (string databaseName in databaseNames)
        {
            using JsonDocument jobs = await QueryAsync(databaseName,
                $"SELECT JOB_NAME, STATUS FROM INFORMATION_SCHEMA.JOBS WHERE JOB_TYPE = 'USER' AND JOB_CATALOG = '{databaseName}'");
            foreach (JsonElement job in jobs.RootElement.EnumerateArray())
            {
                statusOfEachJob[$"{databaseName}.{job.GetProperty("JOB_NAME").GetString()}"] = job.GetProperty("STATUS").GetString()!;
            }
        }
        return statusOfEachJob;
    }

    public async Task<Dictionary<string, string>> ResultOfTheFirstRunOfEveryUserJobAsync(IEnumerable<string> databaseNames, string backupFolderOfTheTest)
    {
        Dictionary<string, string> resultOfEachJob = [];
        foreach (string databaseName in databaseNames)
        {
            using JsonDocument jobs = await QueryAsync(databaseName,
                $"SELECT JOB_NAME, CREATE_SCRIPT FROM INFORMATION_SCHEMA.JOBS WHERE JOB_TYPE = 'USER' AND JOB_CATALOG = '{databaseName}'");
            foreach (JsonElement job in jobs.RootElement.EnumerateArray())
            {
                string jobName = job.GetProperty("JOB_NAME").GetString()!;
                resultOfEachJob[$"{databaseName}.{jobName}"] =
                    await RunOnceAsync(databaseName, jobName, job.GetProperty("CREATE_SCRIPT").GetString()!, backupFolderOfTheTest);
            }
        }
        return resultOfEachJob;
    }

    public async Task RestoreEveryCopyAsync()
    {
        foreach (DatabaseBuildReport report in build.Reports)
        {
            IReadOnlyList<SqlStatementResult> restoreResults = await ExecuteWithoutDatabaseAsync(
                $"CLOSE DATABASE {report.DatabaseName}; DROP DATABASE {report.DatabaseName}; RESTORE DATABASE {report.DatabaseName} FROM '{report.BackupFile}'");
            Assert.All(restoreResults, result => Assert.True(result.Succeeded, result.Message));
            Assert.All(restoreResults, result => Assert.DoesNotContain("Warning:", result.Message, StringComparison.Ordinal));
        }
    }

    public async Task RunEveryExampleQueryWithoutWarningAsync(string editionFolderName, string databaseName, string backupFolderOfTheTest)
    {
        string[] exampleQueryFiles = Directory.GetFiles(Path.Combine(build.Options.SqlFolder, editionFolderName, "queries"), "*.sql")
            .Order(StringComparer.Ordinal)
            .ToArray();
        Assert.NotEmpty(exampleQueryFiles);
        foreach (string exampleQueryFile in exampleQueryFiles)
        {
            string exampleQueryScript = File.ReadAllText(exampleQueryFile).Replace(BACKUP_FOLDER_OF_THE_SCRIPTS, backupFolderOfTheTest, StringComparison.Ordinal);
            List<SqlStatementResult> results = await RunExampleWaitingForItsEventsAsync(databaseName, exampleQueryScript);
            string exampleQueryName = Path.GetFileName(exampleQueryFile);

            Assert.All(results, result => Assert.True(result.Succeeded, $"{exampleQueryName}: {result.Message}"));
            Assert.All(results, result => Assert.DoesNotContain("Warning:", result.Message, StringComparison.Ordinal));
            ExampleQueryRowsAssertions.EveryStatementThatReadsReturnsRows(exampleQueryName, exampleQueryScript, results);
        }
    }

    private async Task<List<SqlStatementResult>> RunExampleWaitingForItsEventsAsync(string databaseName, string exampleQueryScript)
    {
        string[] partsOfTheExample = Regex.Split(exampleQueryScript, $"^(?={Regex.Escape(EVENT_ARRIVES_LATER_MARKER)})", RegexOptions.Multiline);
        string currentDatabaseName = LastDatabaseUsedIn(partsOfTheExample[0], databaseName);
        List<SqlStatementResult> results = [.. await ExecuteAsync(databaseName, partsOfTheExample[0])];
        for (int partIndex = 1; partIndex < partsOfTheExample.Length; partIndex++)
        {
            string part = partsOfTheExample[partIndex];
            Match firstWrite = Regex.Match(part, @"^\s*(INSERT|UPDATE|DELETE)\b", RegexOptions.Multiline | RegexOptions.IgnoreCase);
            string readsBeforeTheFirstWrite = firstWrite.Success ? part[..firstWrite.Index] : part;
            string restOfThePart = firstWrite.Success ? part[firstWrite.Index..] : string.Empty;

            results.AddRange(await ReadUntilEveryReadReturnsRowsAsync(currentDatabaseName, readsBeforeTheFirstWrite));
            currentDatabaseName = LastDatabaseUsedIn(readsBeforeTheFirstWrite, currentDatabaseName);
            if (restOfThePart.Length > 0)
            {
                results.AddRange(await ExecuteAsync(currentDatabaseName, restOfThePart));
                currentDatabaseName = LastDatabaseUsedIn(restOfThePart, currentDatabaseName);
            }
        }
        return results;
    }

    private async Task<IReadOnlyList<SqlStatementResult>> ReadUntilEveryReadReturnsRowsAsync(string databaseName, string reads)
    {
        IReadOnlyList<SqlStatementResult> results = [];
        bool everyReadReturnedRows = false;
        DateTime giveUpAt = DateTime.UtcNow + EventWait;
        while (!everyReadReturnedRows && DateTime.UtcNow < giveUpAt)
        {
            await Task.Delay(TimeSpan.FromSeconds(1));
            results = await ExecuteAsync(databaseName, reads);
            everyReadReturnedRows = !results.Any(ExampleQueryRowsAssertions.StatementReadsNoRows);
        }
        return results;
    }

    private static string LastDatabaseUsedIn(string script, string databaseNameBefore)
    {
        MatchCollection useStatements = Regex.Matches(script, @"^\s*USE\s+(\w+)\s*;", RegexOptions.Multiline | RegexOptions.IgnoreCase);
        string lastDatabaseName = useStatements.Count > 0 ? useStatements[^1].Groups[1].Value : databaseNameBefore;
        return lastDatabaseName;
    }

    public async Task<JsonDocument> QueryAsync(string databaseName, string query)
    {
        IReadOnlyList<SqlStatementResult> results = await ExecuteAsync(databaseName, query);
        Assert.True(results[^1].Succeeded, results[^1].Message);
        JsonDocument rows = JsonDocument.Parse(results[^1].RowsJson!);
        return rows;
    }

    public async Task<IReadOnlyList<SqlStatementResult>> ExecuteAsync(string databaseName, string script)
    {
        IReadOnlyList<SqlStatementResult> results = await ExecuteWithoutDatabaseAsync($"USE {databaseName}; {script}");
        return results;
    }

    public async Task<IReadOnlyList<SqlStatementResult>> ExecuteWithoutDatabaseAsync(string script)
    {
        using IServiceScope engineScope = build.EngineServices.CreateScope();
        IReadOnlyList<SqlStatementResult> results = await engineScope.ServiceProvider.GetRequiredService<ISqlExecutor>()
            .ExecuteAsync(script, null);
        return results;
    }

    private async Task<string> RunOnceAsync(string databaseName, string jobName, string createScript, string backupFolderOfTheTest)
    {
        string firstRunName = jobName + FIRST_RUN_SUFFIX;
        using JsonDocument zone = await QueryAsync(databaseName, $"SELECT TIME_ZONE FROM INFORMATION_SCHEMA.SCHEMATA WHERE CATALOG_NAME = '{databaseName}'");
        string timeZoneName = zone.RootElement[0].GetProperty("TIME_ZONE").GetString() ?? "UTC";
        DateTime runAt = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow.AddSeconds(3), TimeZoneInfo.FindSystemTimeZoneById(timeZoneName)).DateTime;
        string runAtText = runAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        string firstRunScript = Regex.Replace(createScript, $@"\bJOB {jobName}\b", $"JOB {firstRunName}");
        firstRunScript = Regex.Replace(firstRunScript, @"SCHEDULE EVERY .*? STARTS TIMESTAMP '[^']*'", $"SCHEDULE AT TIMESTAMP '{runAtText}'", RegexOptions.Singleline);
        firstRunScript = firstRunScript.Replace(BACKUP_FOLDER_OF_THE_SCRIPTS, backupFolderOfTheTest, StringComparison.Ordinal);
        IReadOnlyList<SqlStatementResult> results = await ExecuteAsync(databaseName, firstRunScript);
        Assert.All(results, result => Assert.True(result.Succeeded, $"{firstRunName}: {result.Message}\n{firstRunScript}"));

        string? runResult = null;
        DateTime giveUpAt = DateTime.UtcNow + FirstRunWait;
        while (runResult is null && DateTime.UtcNow < giveUpAt)
        {
            await Task.Delay(TimeSpan.FromSeconds(1));
            using JsonDocument runs = await QueryAsync(databaseName,
                $"SELECT OUTCOME, ERROR FROM INFORMATION_SCHEMA.JOB_RUNS WHERE JOB_CATALOG = '{databaseName}' AND JOB_NAME = '{firstRunName}'");
            if (runs.RootElement.GetArrayLength() > 0)
            {
                JsonElement run = runs.RootElement[0];
                runResult = run.GetProperty("OUTCOME").GetString() == "OK" ? "OK" : $"{run.GetProperty("OUTCOME").GetString()} {run.GetProperty("ERROR")}";
            }
        }
        return runResult ?? $"it did not run in {FirstRunWait.TotalMinutes} minutes";
    }
}
