using System.Text.Json;
using AmbesaSql.Entities.Exceptions;
using AmbesaSql.Entities.Interfaces.SQL;
using AmbesaSql.Entities.Sql;
using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Encryption;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Recognition;

public static class CopyCatalogReader
{
    public static async Task<CopyCatalog> ReadAsync(IAmbesaSqlDatabases databases, StorePassword? storePassword = null)
    {
        List<ShownStatement> queriesThatRan = [];
        List<DatabaseCatalog> databaseCatalogs = [];
        await using IDatabaseSession session = await databases.OpenAsync();
        CatalogAnswer schemata = await RunAsync(session, CatalogQueries.Databases, queriesThatRan);
        foreach (JsonElement row in schemata.Rows)
        {
            string databaseName = CatalogRows.TextOf(row, "CATALOG_NAME") ?? string.Empty;
            string? canonicalName = SampleDatabaseNames.Canonical(databaseName);
            if (canonicalName is not null)
            {
                bool hasEncryptionKey = CatalogRows.IsYes(row, "ENCRYPTION_KEY");
                if (hasEncryptionKey && canonicalName == SampleDatabaseNames.STORE && storePassword is not null && storePassword.IsGiven)
                {
                    await RunAsync(session, EncryptionStatements.OpenKey(databaseName), queriesThatRan, storePassword.Parameters);
                }
                databaseCatalogs.Add(await ReadDatabaseAsync(session, databaseName, canonicalName, CatalogRows.TextOf(row, "FOLDER"),
                    hasEncryptionKey, queriesThatRan));
            }
        }
        List<DatabaseCatalog> inRestoreOrder = databaseCatalogs.OrderBy(database => SampleDatabaseNames.RestoreOrderOf(database.Name)).ToList();
        CopyCatalog copyCatalog = new CopyCatalog(inRestoreOrder, queriesThatRan);
        return copyCatalog;
    }

    private static async Task<DatabaseCatalog> ReadDatabaseAsync(IDatabaseSession session, string databaseName, string canonicalName, string? folder,
        bool hasEncryptionKey, List<ShownStatement> queriesThatRan)
    {
        CatalogAnswer tables = await RunAsync(session, CatalogQueries.Tables(databaseName), queriesThatRan);
        DatabaseCatalog databaseCatalog;
        if (tables.FailureMessage is not null)
        {
            databaseCatalog = new DatabaseCatalog(canonicalName, folder, hasEncryptionKey, tables.FailureMessage, [], [], [], [], null);
        }
        else
        {
            CatalogAnswer jobs = await RunAsync(session, CatalogQueries.Jobs(databaseName), queriesThatRan);
            CatalogAnswer events = await RunAsync(session, CatalogQueries.Events(databaseName), queriesThatRan);
            CatalogAnswer eventLinks = await RunAsync(session, CatalogQueries.EventLinks(databaseName), queriesThatRan);
            CatalogAnswer size = await RunAsync(session, CatalogQueries.Size(databaseName), queriesThatRan);
            string? firstFailure = new[] { jobs, events, eventLinks, size }.Select(answer => answer.FailureMessage).FirstOrDefault(message => message is not null);
            databaseCatalog = new DatabaseCatalog(canonicalName, folder, hasEncryptionKey, firstFailure,
                tables.Rows.Select(row => new CatalogTable(CatalogRows.TextOf(row, "TABLE_NAME") ?? string.Empty, CatalogRows.TextOf(row, "TABLE_TYPE") ?? string.Empty,
                    CatalogRows.NumberOf(row, "ROW_COUNT"), CatalogRows.IsYes(row, "ENCRYPTED"), CatalogRows.TextOf(row, "TTL_COLUMN"))).ToList(),
                jobs.Rows.Select(row => new CatalogJob(CatalogRows.TextOf(row, "JOB_NAME") ?? string.Empty, CatalogRows.TextOf(row, "JOB_TYPE") ?? string.Empty,
                    CatalogRows.TextOf(row, "STATUS") ?? string.Empty, CatalogRows.TextOf(row, "JOB_DEFINITION"))).ToList(),
                events.Rows.Select(row => new CatalogEvent(CatalogRows.TextOf(row, "EVENT_NAME") ?? string.Empty,
                    CatalogRows.TextOf(row, "STATUS") ?? string.Empty)).ToList(),
                eventLinks.Rows.Select(row => new CatalogEventLink(CatalogRows.TextOf(row, "LINK_NAME") ?? string.Empty,
                    CatalogRows.TextOf(row, "STATUS") ?? string.Empty, CatalogRows.TextOf(row, "SOURCE_SERVER"))).ToList(),
                SizeOf(size));
        }
        return databaseCatalog;
    }

    private static DatabaseSize? SizeOf(CatalogAnswer size)
    {
        DatabaseSize? databaseSize = null;
        if (size.Rows.Count == 1)
        {
            JsonElement row = size.Rows[0];
            databaseSize = new DatabaseSize(CatalogRows.NumberOf(row, "TABLE_COUNT") ?? 0, CatalogRows.NumberOf(row, "EVENT_TABLES") ?? 0,
                CatalogRows.NumberOf(row, "FILE_COUNT") ?? 0, CatalogRows.NumberOf(row, "SIZE_BYTES") ?? 0);
        }
        return databaseSize;
    }

    private static async Task<CatalogAnswer> RunAsync(IDatabaseSession session, ShownStatement query, List<ShownStatement> queriesThatRan,
        object? parameters = null)
    {
        queriesThatRan.Add(query);
        CatalogAnswer answer;
        try
        {
            IReadOnlyList<SqlStatementResult> results = await session.ExecuteAsync(query.Sql, parameters);
            SqlStatementResult? failedResult = results.FirstOrDefault(result => !result.Succeeded);
            if (failedResult is not null)
            {
                answer = new CatalogAnswer([], failedResult.Message);
            }
            else
            {
                using JsonDocument rows = JsonDocument.Parse(results[^1].RowsJson ?? "[]");
                answer = new CatalogAnswer(rows.RootElement.EnumerateArray().Select(row => row.Clone()).ToList(), null);
            }
        }
        catch (AmbesaSqlException engineError)
        {
            answer = new CatalogAnswer([], engineError.Message);
        }
        return answer;
    }

    private sealed record CatalogAnswer(IReadOnlyList<JsonElement> Rows, string? FailureMessage);
}
