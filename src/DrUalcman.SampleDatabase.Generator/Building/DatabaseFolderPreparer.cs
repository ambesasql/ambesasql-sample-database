using DrUalcman.SampleDatabase.Generator.Options;
using DrUalcman.SampleDatabase.Generator.Schema;

namespace DrUalcman.SampleDatabase.Generator.Building;

/// <summary>
/// Leaves the root of the generator with only the databases of the edition being built, new and empty, in build/&lt;edition&gt;: the
/// databases of an earlier run go away (Community allows only one), and so do their folders. A database with a password gets its key, and
/// the session that creates it keeps it for the whole build.
/// </summary>
public sealed class DatabaseFolderPreparer(SqlScriptRunner runner)
{
    public async Task PrepareAsync(GeneratorOptions options, IReadOnlyList<SampleDatabasePlan> databasePlans)
    {
        foreach (string databaseName in EditionDatabasePlans.EveryDatabaseName)
        {
            await runner.RunAsync($"DROP DATABASE IF EXISTS {databaseName}", $"Dropping {databaseName} of an earlier run");
        }
        FolderRemover.RemoveIfExists(options.BuildFolder);
        Directory.CreateDirectory(options.BuildFolder);
        string buildFolder = options.BuildFolder.Replace('\\', '/');
        foreach (SampleDatabasePlan databasePlan in databasePlans)
        {
            await runner.RunAsync(
                $"CREATE DATABASE {databasePlan.DatabaseName} LOCATION '{buildFolder}' LOCALE 'es-ES' TIME ZONE 'Europe/Madrid'" +
                (databasePlan.Password is null ? "" : $" PASSWORD '{databasePlan.Password}'"),
                $"Creating {databasePlan.DatabaseName}");
        }
    }
}
