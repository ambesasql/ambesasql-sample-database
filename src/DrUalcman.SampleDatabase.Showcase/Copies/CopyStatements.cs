using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Copies;

public static class CopyStatements
{
    public static ShownStatement Restore(SampleCopyFile copyFile, string? databaseFolder)
    {
        ShownStatement statement = Restore(copyFile, databaseFolder, copyFile.FilePath);
        return statement;
    }

    public static ShownStatement Restore(SampleCopyFile copyFile, string? databaseFolder, string filePathAsTheEngineReadsIt)
    {
        string location = databaseFolder is null ? string.Empty : $" LOCATION {SqlTextLiteral.Quote(databaseFolder)}";
        ShownStatement statement = new ShownStatement($"Restore {copyFile.DatabaseName} from {copyFile.FileName}",
            $"RESTORE DATABASE {copyFile.DatabaseName} FROM {SqlTextLiteral.Quote(filePathAsTheEngineReadsIt)}{location};");
        return statement;
    }

    public static ShownStatement Drop(string databaseName)
    {
        ShownStatement statement = new ShownStatement($"Drop {databaseName}", $"DROP DATABASE IF EXISTS {databaseName};");
        return statement;
    }

    public static ShownStatement Adopt(string databaseName, string databaseFolder)
    {
        ShownStatement statement = new ShownStatement($"Adopt {databaseName}, which is in the folder but this program does not know",
            $"CREATE DATABASE {databaseName} LOCATION {SqlTextLiteral.Quote(databaseFolder)} FOR ATTACH;");
        return statement;
    }
}
