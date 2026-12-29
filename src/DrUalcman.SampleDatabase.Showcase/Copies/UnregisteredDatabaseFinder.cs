namespace DrUalcman.SampleDatabase.Showcase.Copies;

public static class UnregisteredDatabaseFinder
{
    public static IReadOnlyList<string> Find(string databaseFolder, IReadOnlyList<RestoredDatabase> registeredDatabases)
    {
        List<string> unregisteredDatabaseNames = SampleDatabaseNames.All
            .Where(databaseName => registeredDatabases.All(registered => registered.Name != databaseName))
            .Where(databaseName => FolderHasSomething(Path.Combine(databaseFolder, databaseName.ToLowerInvariant())))
            .ToList();
        return unregisteredDatabaseNames;
    }

    private static bool FolderHasSomething(string folder)
    {
        bool hasSomething = Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any();
        return hasSomething;
    }
}
