using System.Globalization;

namespace DrUalcman.SampleDatabase.Showcase.Recognition;

public static class CopyDatabaseSummaries
{
    public const int BIGGEST_TABLES_SHOWN = 5;

    public static CopyDatabaseSummary Of(DatabaseCatalog database)
    {
        CopyDatabaseSummary summary;
        if (!database.CatalogIsReadable && database.Tables.Count == 0)
        {
            summary = new CopyDatabaseSummary(database.Name, database.Folder, "Its catalog is not read", string.Empty, database.UnreadableCatalogMessage);
        }
        else
        {
            string tablesAndSize = database.Size is null
                ? $"{database.Tables.Count(table => table.IsBaseTable)} tables"
                : $"{database.Size.TableCount} tables, {database.Size.EventTables} event queues, {database.Size.FileCount.ToString("N0", CultureInfo.InvariantCulture)} files, {database.Size.SizeText}";
            string biggestTables = string.Join(" · ", database.Tables.Where(table => table.IsBaseTable && table.RowCount is not null)
                .OrderByDescending(table => table.RowCount).Take(BIGGEST_TABLES_SHOWN)
                .Select(table => $"{table.Name} {table.RowCount!.Value.ToString("N0", CultureInfo.InvariantCulture)}"));
            int encryptedTablesWithoutCount = database.Tables.Count(table => table.Encrypted && table.RowCount is null);
            string? note = encryptedTablesWithoutCount > 0
                ? $"{encryptedTablesWithoutCount} encrypted tables: their rows are counted once the password of {database.Name} is given."
                : database.UnreadableCatalogMessage;
            summary = new CopyDatabaseSummary(database.Name, database.Folder, tablesAndSize, biggestTables, note);
        }
        return summary;
    }
}
