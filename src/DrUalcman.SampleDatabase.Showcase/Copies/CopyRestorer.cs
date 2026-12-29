using AmbesaSql.Entities.Interfaces.SQL;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Copies;

public static class CopyRestorer
{
    public static async Task<IReadOnlyList<StatementOutcome>> RestoreAsync(IAmbesaSqlDatabases databases, IReadOnlyList<SampleCopyFile> copyFiles,
        string? databaseFolder, IProgress<SampleCopyFile> databaseStarted, CancellationToken cancellationToken,
        Func<SampleCopyFile, string>? filePathAsTheEngineReadsIt = null)
    {
        List<StatementOutcome> outcomes = [];
        int fileIndex = 0;
        bool cancelled = false;
        while (fileIndex < copyFiles.Count && !cancelled)
        {
            SampleCopyFile copyFile = copyFiles[fileIndex];
            databaseStarted.Report(copyFile);
            string filePath = filePathAsTheEngineReadsIt?.Invoke(copyFile) ?? copyFile.FilePath;
            StatementOutcome outcome = await StatementRunner.RunShownAsync(databases, CopyStatements.Restore(copyFile, databaseFolder, filePath),
                cancellationToken);
            outcomes.Add(outcome);
            cancelled = outcome.Cancelled || cancellationToken.IsCancellationRequested;
            fileIndex++;
        }
        return outcomes;
    }
}
