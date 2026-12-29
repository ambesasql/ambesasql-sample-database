using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Recognition;

public sealed record CopyCatalog(IReadOnlyList<DatabaseCatalog> Databases, IReadOnlyList<ShownStatement> QueriesThatRan)
{
    public DatabaseCatalog? Database(string databaseName)
    {
        DatabaseCatalog? database = Databases.FirstOrDefault(catalog => string.Equals(catalog.Name, databaseName, StringComparison.OrdinalIgnoreCase));
        return database;
    }
}
