using DrUalcman.SampleDatabase.Generator.Options;

namespace DrUalcman.SampleDatabase.Generator.Building;

/// <summary>
/// The copy people download: downloads/&lt;edition&gt;/DrUalcman-&lt;Edition&gt;-&lt;Database&gt;.zip, a name that no other copy has, because
/// the official site counts the downloads by the name of the file.
/// </summary>
public sealed class DatabaseBackupWriter(SqlScriptRunner runner)
{
    public static string BackupFileName(SampleEdition edition, string databaseName) => $"DrUalcman-{edition}-{databaseName}.zip";

    public async Task<string> WriteAsync(GeneratorOptions options, string databaseName)
    {
        Directory.CreateDirectory(options.DownloadsFolder);
        string backupFile = Path.Combine(options.DownloadsFolder, BackupFileName(options.Edition, databaseName));
        if (File.Exists(backupFile))
        {
            File.Delete(backupFile);
        }
        await runner.RunAsync($"BACKUP DATABASE {databaseName} TO '{backupFile.Replace('\\', '/')}'", $"Copying {databaseName}");
        return backupFile;
    }
}
