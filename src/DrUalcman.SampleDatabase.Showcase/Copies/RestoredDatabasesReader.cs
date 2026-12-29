using System.Text.Json;
using AmbesaSql.Entities.Interfaces.SQL;
using AmbesaSql.Entities.Sql;

namespace DrUalcman.SampleDatabase.Showcase.Copies;

public static class RestoredDatabasesReader
{
    public const string DATABASES_QUERY = "SELECT CATALOG_NAME, FOLDER FROM INFORMATION_SCHEMA.SCHEMATA ORDER BY CATALOG_NAME";

    public static async Task<IReadOnlyList<RestoredDatabase>> ReadAsync(IAmbesaSqlDatabases databases)
    {
        await using IDatabaseSession session = await databases.OpenAsync();
        IReadOnlyList<SqlStatementResult> results = await session.ExecuteAsync(DATABASES_QUERY);
        using JsonDocument rows = JsonDocument.Parse(results[^1].RowsJson ?? "[]");
        List<RestoredDatabase> restoredDatabases = [];
        foreach (JsonElement row in rows.RootElement.EnumerateArray())
        {
            string? canonicalName = SampleDatabaseNames.Canonical(row.GetProperty("CATALOG_NAME").GetString() ?? string.Empty);
            if (canonicalName is not null)
            {
                JsonElement folder = row.GetProperty("FOLDER");
                restoredDatabases.Add(new RestoredDatabase(canonicalName, folder.ValueKind == JsonValueKind.String ? folder.GetString() : null));
            }
        }
        List<RestoredDatabase> inRestoreOrder = restoredDatabases.OrderBy(database => SampleDatabaseNames.RestoreOrderOf(database.Name)).ToList();
        return inRestoreOrder;
    }
}
