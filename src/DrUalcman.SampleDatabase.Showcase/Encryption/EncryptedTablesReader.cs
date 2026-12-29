using AmbesaSql.Entities.Interfaces.SQL;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Encryption;

public static class EncryptedTablesReader
{
    public static async Task<EncryptedTablesRead> ReadAsync(IAmbesaSqlDatabases engineDatabases, string storeDatabase, StorePassword password)
    {
        ShownStatement statement = EncryptionStatements.EncryptedTables(storeDatabase, password.IsGiven);
        StatementOutcome outcome = await StatementRunner.RunAsync(engineDatabases, statement, statement.Sql, password.Parameters);
        List<EncryptedTable> tables = JsonRows.Of(outcome.RowsJson)
            .Select(row => new EncryptedTable(JsonRows.TextOf(row, "TABLE_NAME") ?? string.Empty, JsonRows.IntegerOf(row, "ROW_COUNT"),
                JsonRows.TextOf(row, "TABLE_COMMENT")))
            .ToList();
        EncryptedTablesRead read = new EncryptedTablesRead(outcome, tables);
        return read;
    }

    public static async Task<StatementOutcome> ReadTableAsync(IAmbesaSqlDatabases engineDatabases, string storeDatabase, string tableName,
        StorePassword password)
    {
        ShownStatement statement = EncryptionStatements.ReadTable(storeDatabase, tableName, password.IsGiven);
        StatementOutcome outcome = await StatementRunner.RunAsync(engineDatabases, statement, statement.Sql, password.Parameters);
        return outcome;
    }
}
