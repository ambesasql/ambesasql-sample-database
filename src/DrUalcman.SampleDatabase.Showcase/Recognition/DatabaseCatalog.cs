namespace DrUalcman.SampleDatabase.Showcase.Recognition;

public sealed record DatabaseCatalog(string Name, string? Folder, bool HasEncryptionKey, string? UnreadableCatalogMessage,
    IReadOnlyList<CatalogTable> Tables, IReadOnlyList<CatalogJob> Jobs, IReadOnlyList<CatalogEvent> Events, IReadOnlyList<CatalogEventLink> EventLinks,
    DatabaseSize? Size)
{
    public bool CatalogIsReadable => UnreadableCatalogMessage is null;

    public bool HasTable(string tableName)
    {
        bool hasTable = Tables.Any(table => table.IsBaseTable && string.Equals(table.Name, tableName, StringComparison.OrdinalIgnoreCase));
        return hasTable;
    }
}
