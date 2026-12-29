using System.Text.Json;
using AmbesaSql.Entities.Interfaces.SQL;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Jobs;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.RowExpiry;

public static class RowExpiryReader
{
    public static async Task<RowExpiryRead> ReadAsync(IAmbesaSqlDatabases engineDatabases, IReadOnlyList<string> databaseNames)
    {
        StatementOutcome tablesOutcome = await StatementRunner.RunShownAsync(engineDatabases, RowExpiryStatements.TablesWithExpiry(databaseNames));
        StatementOutcome passesOutcome = await StatementRunner.RunShownAsync(engineDatabases, RowExpiryStatements.Passes(databaseNames));
        IReadOnlyList<JsonElement> tableRows = JsonRows.Of(tablesOutcome.RowsJson);
        IReadOnlyList<JsonElement> passRows = JsonRows.Of(passesOutcome.RowsJson);
        List<TableWithExpiry> tables = tableRows
            .Where(row => JsonRows.TextOf(row, "TTL_COLUMN") is not null)
            .Select(row => TableOf(row, tableRows, passRows))
            .ToList();
        RowExpiryRead read = new RowExpiryRead([tablesOutcome, passesOutcome], tables);
        return read;
    }

    public static async Task<RowExpiryPassesRead> ReadPassesAsync(IAmbesaSqlDatabases engineDatabases, string databaseName, string tableName)
    {
        StatementOutcome outcome = await StatementRunner.RunShownAsync(engineDatabases, RowExpiryStatements.PassesOf(databaseName, tableName));
        List<RowExpiryPass> passes = JsonRows.Of(outcome.RowsJson).Select(PassOf).ToList();
        RowExpiryPassesRead read = new RowExpiryPassesRead(outcome, passes);
        return read;
    }

    private static TableWithExpiry TableOf(JsonElement tableRow, IReadOnlyList<JsonElement> tableRows, IReadOnlyList<JsonElement> passRows)
    {
        string databaseName = JsonRows.TextOf(tableRow, "TABLE_CATALOG") ?? string.Empty;
        string tableName = JsonRows.TextOf(tableRow, "TABLE_NAME") ?? string.Empty;
        string? target = JsonRows.TextOf(tableRow, "TTL_TARGET");
        JsonElement? targetRow = target is null ? null : RowNamed(tableRows, "TABLE_CATALOG", databaseName, "TABLE_NAME", target);
        JsonElement? passRow = RowNamed(passRows, "JOB_CATALOG", databaseName, "JOB_NAME", tableName);
        TableWithExpiry table = new TableWithExpiry(
            databaseName,
            tableName,
            JsonRows.IntegerOf(tableRow, "ROW_COUNT"),
            JsonRows.TextOf(tableRow, "TTL_COLUMN") ?? string.Empty,
            JsonRows.TextOf(tableRow, "TTL_AFTER") ?? string.Empty,
            target,
            targetRow is JsonElement archive ? JsonRows.IntegerOf(archive, "ROW_COUNT") : null,
            passRow is JsonElement statusRow ? JsonRows.TextOf(statusRow, "STATUS") ?? string.Empty : string.Empty,
            passRow is JsonElement nextRow ? CatalogTime.Parse(JsonRows.TextOf(nextRow, "NEXT_RUN")) : null,
            passRow is JsonElement lastRow ? CatalogTime.Parse(JsonRows.TextOf(lastRow, "LAST_STARTED")) : null,
            passRow is JsonElement resultRow ? JsonRows.TextOf(resultRow, "LAST_RESULT") : null,
            passRow is JsonElement errorRow ? JsonRows.TextOf(errorRow, "LAST_ERROR") : null);
        return table;
    }

    private static JsonElement? RowNamed(IReadOnlyList<JsonElement> rows, string schemaColumn, string schema, string nameColumn, string name)
    {
        JsonElement? row = rows
            .Where(candidate => string.Equals(JsonRows.TextOf(candidate, schemaColumn), schema, StringComparison.OrdinalIgnoreCase)
                && string.Equals(JsonRows.TextOf(candidate, nameColumn), name, StringComparison.OrdinalIgnoreCase))
            .Select(candidate => (JsonElement?)candidate)
            .FirstOrDefault();
        return row;
    }

    private static RowExpiryPass PassOf(JsonElement row)
    {
        RowExpiryPass pass = new RowExpiryPass(
            CatalogTime.Parse(JsonRows.TextOf(row, "STARTED_AT")),
            CatalogTime.Parse(JsonRows.TextOf(row, "ENDED_AT")),
            JsonRows.TextOf(row, "OUTCOME") ?? string.Empty,
            JsonRows.IntegerOf(row, "ROWS_AFFECTED"),
            JsonRows.IntegerOf(row, "SKIPPED_ROWS"),
            JsonRows.TextOf(row, "ERROR"));
        return pass;
    }
}
