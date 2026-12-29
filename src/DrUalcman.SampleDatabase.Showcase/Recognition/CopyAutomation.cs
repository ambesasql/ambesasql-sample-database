using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Recognition;

public static class CopyAutomation
{
    public const string BACKUP_FOLDER = @"C:\Backups\DrUalcman\";

    public static bool HasAutomation(CopyCatalog catalog)
    {
        bool hasAutomation = catalog.Databases.Any(database => database.Jobs.Count > 0 || database.Events.Count > 0 || database.EventLinks.Count > 0);
        return hasAutomation;
    }

    public static string WhenItRuns(EngineMode mode)
    {
        string whenItRuns = mode == EngineMode.EngineInThisProgram
            ? "The jobs, the row expiries (TTL) and the events of this copy run inside the engine, and the engine is inside this program: they only " +
              "run while it is open. A job that should have run while it was closed runs once when the program opens again. This program does not " +
              "change the automation of the copy."
            : "The jobs, the row expiries (TTL) and the events of this copy run in AmbesaSQL® Server, whether this program is open or not. This " +
              "program does not change the automation of the copy.";
        return whenItRuns;
    }

    public static string? BackupsExplanation(CopyCatalog catalog)
    {
        List<string> backupJobs = catalog.Databases.SelectMany(database => database.Jobs.Where(job => job.MakesBackups)
            .Select(job => $"{job.Name} of {database.Name}")).ToList();
        string? explanation = backupJobs.Count == 0
            ? null
            : $"{string.Join(", ", backupJobs)} write their copies to {BACKUP_FOLDER} on the machine that runs the engine. On Linux and macOS that " +
              "path is not complete and they fail: their error is seen in INFORMATION_SCHEMA.JOB_RUNS. To take them away, run this:";
        return explanation;
    }

    public static ShownStatement? DropBackupJobs(CopyCatalog catalog)
    {
        List<string> lines = [];
        foreach (DatabaseCatalog database in catalog.Databases.Where(database => database.Jobs.Any(job => job.MakesBackups)))
        {
            lines.Add($"USE {database.Name};");
            lines.AddRange(database.Jobs.Where(job => job.MakesBackups).Select(job => $"DROP JOB {job.Name};"));
        }
        ShownStatement? statement = lines.Count == 0 ? null : new ShownStatement("Drop the backup jobs of the copy", string.Join(Environment.NewLine, lines));
        return statement;
    }
}
