using DrUalcman.SampleDatabase.Generator.Building;
using DrUalcman.SampleDatabase.Generator.Options;
using DrUalcman.SampleDatabase.Generator.Schema;

namespace DrUalcman.SampleDatabase.Generator.Tests;

/// <summary>
/// The copies already built, the ones people download, in the folder that the variable names, with one folder for each edition. With the
/// variable the fixtures build nothing, and only the tests that restore the copies and run the example queries on them have what they need.
/// </summary>
public static class FinishedCopies
{
    public const string FOLDER_VARIABLE = "DRUALCMAN_DOWNLOADS_FOLDER";

    public static bool AreTested => !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(FOLDER_VARIABLE));

    public static IReadOnlyList<DatabaseBuildReport> ReportsFor(SampleEdition edition)
    {
        string editionFolder = Path.Combine(Environment.GetEnvironmentVariable(FOLDER_VARIABLE)!, edition.ToString().ToLowerInvariant());
        List<DatabaseBuildReport> reports = new List<DatabaseBuildReport>();
        foreach (SampleDatabasePlan databasePlan in EditionDatabasePlans.For(edition))
        {
            string backupFile = Path.Combine(editionFolder, DatabaseBackupWriter.BackupFileName(edition, databasePlan.DatabaseName));
            reports.Add(new DatabaseBuildReport(databasePlan.DatabaseName, 0, new DatabaseMeasures(0, 0, 0, 0), backupFile, TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero));
        }
        return reports;
    }

    public static string RestoreScriptOf(DatabaseBuildReport report)
    {
        string closeTheBuiltDatabase = AreTested ? string.Empty : $"CLOSE DATABASE {report.DatabaseName}; ";
        return $"{closeTheBuiltDatabase}DROP DATABASE IF EXISTS {report.DatabaseName}; RESTORE DATABASE {report.DatabaseName} FROM '{report.BackupFile}'";
    }
}
