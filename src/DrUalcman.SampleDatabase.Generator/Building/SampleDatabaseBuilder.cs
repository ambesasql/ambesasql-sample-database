using System.Diagnostics;
using AmbesaSql.Entities.Interfaces.SQL;
using DrUalcman.SampleDatabase.Generator.Data;
using DrUalcman.SampleDatabase.Generator.Data.Generators;
using DrUalcman.SampleDatabase.Generator.Options;
using DrUalcman.SampleDatabase.Generator.Schema;
using Microsoft.Extensions.DependencyInjection;

namespace DrUalcman.SampleDatabase.Generator.Building;

/// <summary>
/// Builds the databases of an edition: creates them in build/&lt;edition&gt;, runs the schema scripts of each one and inserts the generated
/// data of the parts it holds, checking that every row is there; then, once every database has its data, runs their automation scripts (triggers, materialized views, change
/// tracking, jobs, row expiry, whose first pass it waits for), which may name a table of the other database; and last checks each one (no warning, the limits of the edition)
/// and copies it to downloads/&lt;edition&gt;. The jobs and the row expiry run only during the automation, so the copies hold what the build wrote; once copied, they run again in the root, where
/// whoever started the build may restore the copies. Each build has its own scope of the engine, so no session of an earlier build keeps a database
/// open.
/// </summary>
public sealed class SampleDatabaseBuilder(IServiceProvider engineServices, TextWriter progress)
{
    public async Task<IReadOnlyList<DatabaseBuildReport>> BuildAsync(GeneratorOptions options)
    {
        List<DatabaseBuildReport> reports = new List<DatabaseBuildReport>();
        IReadOnlyList<SampleDatabasePlan> databasePlans = EditionDatabasePlans.For(options.Edition);
        using IServiceScope engineScope = engineServices.CreateScope();
        SqlScriptRunner runner = new SqlScriptRunner(engineScope.ServiceProvider.GetRequiredService<ISqlExecutor>());
        JobSchedulerSwitch jobSchedulerSwitch = new JobSchedulerSwitch(runner);
        await jobSchedulerSwitch.TurnOffAsync();
        await new DatabaseFolderPreparer(runner).PrepareAsync(options, databasePlans);
        GeneratedDataSet dataSet = SampleDataGenerator.Generate(options.Scale);
        SchemaScriptCatalog scriptCatalog = new SchemaScriptCatalog(options.SqlFolder);
        InsertBatchWriter batchWriter = new InsertBatchWriter(runner);
        DatabaseBackupWriter backupWriter = new DatabaseBackupWriter(runner);
        DatabaseBuildChecker buildChecker = new DatabaseBuildChecker(runner);
        RowExpiryFirstPassWaiter expiryWaiter = new RowExpiryFirstPassWaiter(runner);
        Dictionary<string, TimeSpan> schemaTimeOfEachDatabase = new Dictionary<string, TimeSpan>();
        Dictionary<string, TimeSpan> dataTimeOfEachDatabase = new Dictionary<string, TimeSpan>();
        Dictionary<string, int> rowCountOfEachDatabase = new Dictionary<string, int>();
        foreach (SampleDatabasePlan databasePlan in databasePlans)
        {
            Stopwatch stepTime = Stopwatch.StartNew();
            await RunScriptsAsync(runner, options, scriptCatalog.ScriptFilesFor(options.Edition, databasePlan, SchemaScriptStage.Schema), databasePlan.DatabaseName);
            schemaTimeOfEachDatabase[databasePlan.DatabaseName] = stepTime.Elapsed;
            stepTime.Restart();
            int rowCount = 0;
            foreach (GeneratedTable table in dataSet.TablesOf(databasePlan.SchemaParts, options.Edition))
            {
                Stopwatch tableTime = Stopwatch.StartNew();
                await batchWriter.WriteAsync(table, databasePlan.DatabaseName);
                rowCount += table.Rows.Count;
                progress.WriteLine($"{databasePlan.DatabaseName}.{table.TableName}: {table.Rows.Count} rows in {tableTime.Elapsed.TotalSeconds:0.0} s");
            }
            await buildChecker.CheckEveryRowAsync(databasePlan.DatabaseName, dataSet.TablesOf(databasePlan.SchemaParts, options.Edition));
            rowCountOfEachDatabase[databasePlan.DatabaseName] = rowCount;
            dataTimeOfEachDatabase[databasePlan.DatabaseName] = stepTime.Elapsed;
        }
        await jobSchedulerSwitch.TurnOnAsync();
        foreach (SampleDatabasePlan databasePlan in databasePlans)
        {
            Stopwatch stepTime = Stopwatch.StartNew();
            await RunScriptsAsync(runner, options, scriptCatalog.ScriptFilesFor(options.Edition, databasePlan, SchemaScriptStage.Automation), databasePlan.DatabaseName);
            await expiryWaiter.WaitAsync(databasePlan.DatabaseName);
            dataTimeOfEachDatabase[databasePlan.DatabaseName] += stepTime.Elapsed;
        }
        await jobSchedulerSwitch.TurnOffAsync();
        foreach (SampleDatabasePlan databasePlan in databasePlans)
        {
            Stopwatch stepTime = Stopwatch.StartNew();
            TimeSpan schemaTime = schemaTimeOfEachDatabase[databasePlan.DatabaseName];
            TimeSpan dataTime = dataTimeOfEachDatabase[databasePlan.DatabaseName];
            int rowCount = rowCountOfEachDatabase[databasePlan.DatabaseName];
            DatabaseMeasures measures = await buildChecker.MeasureWithinTheEditionAsync(options.Edition, databasePlan.DatabaseName);
            progress.WriteLine($"{databasePlan.DatabaseName}: {measures.CountedTables} tables as the license counts them, {measures.FileCount} files, {measures.SizeBytes / 1024.0 / 1024.0:0.0} MB");
            stepTime.Restart();
            string backupFile = await backupWriter.WriteAsync(options, databasePlan.DatabaseName);
            TimeSpan backupTime = stepTime.Elapsed;
            progress.WriteLine($"{databasePlan.DatabaseName}: copied to {backupFile} in {backupTime.TotalSeconds:0.0} s");
            reports.Add(new DatabaseBuildReport(databasePlan.DatabaseName, rowCount, measures, backupFile, schemaTime, dataTime, backupTime));
        }
        await jobSchedulerSwitch.TurnOnAsync();
        return reports;
    }

    private async Task RunScriptsAsync(SqlScriptRunner runner, GeneratorOptions options, IReadOnlyList<string> scriptFiles, string databaseName)
    {
        foreach (string scriptFile in scriptFiles)
        {
            progress.WriteLine($"{databaseName}: {Path.GetRelativePath(options.RepositoryFolder, scriptFile)}");
            string script = "USE " + databaseName + ";" + Environment.NewLine + await File.ReadAllTextAsync(scriptFile);
            await runner.RunAsync(script, Path.GetFileName(scriptFile));
        }
    }
}
