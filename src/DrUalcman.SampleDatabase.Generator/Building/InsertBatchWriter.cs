using System.Text;
using DrUalcman.SampleDatabase.Generator.Data;

namespace DrUalcman.SampleDatabase.Generator.Building;

/// <summary>
/// Writes a generated table in batches: INSERT statements of several rows, several of them in one transaction, so that each file of a row
/// is written once and the journal of a transaction stays small.
/// </summary>
public sealed class InsertBatchWriter(SqlScriptRunner runner)
{
    public const int ROWS_PER_STATEMENT = 100;

    public async Task WriteAsync(GeneratedTable table, string databaseName)
    {
        int firstRowOfTheTransaction = 0;
        while (firstRowOfTheTransaction < table.Rows.Count)
        {
            int rowsInTheTransaction = Math.Min(table.RowsPerTransaction,table.Rows.Count - firstRowOfTheTransaction);
            StringBuilder script = new StringBuilder();
            script.Append("USE ").Append(databaseName).AppendLine(";");
            script.AppendLine("BEGIN;");
            int firstRowOfTheStatement = firstRowOfTheTransaction;
            while (firstRowOfTheStatement < firstRowOfTheTransaction + rowsInTheTransaction)
            {
                int rowsInTheStatement = Math.Min(ROWS_PER_STATEMENT, firstRowOfTheTransaction + rowsInTheTransaction - firstRowOfTheStatement);
                AppendInsert(script, table, firstRowOfTheStatement, rowsInTheStatement);
                firstRowOfTheStatement += rowsInTheStatement;
            }
            script.AppendLine("COMMIT;");
            await runner.RunAsync(script.ToString(), $"Inserting rows {firstRowOfTheTransaction + 1}-{firstRowOfTheTransaction + rowsInTheTransaction} of {table.TableName}");
            firstRowOfTheTransaction += rowsInTheTransaction;
        }
    }

    private static void AppendInsert(StringBuilder script, GeneratedTable table, int firstRow, int rowCount)
    {
        script.Append("INSERT INTO ").Append(table.TableName).Append(" (").AppendJoin(", ", table.ColumnNames).AppendLine(") VALUES");
        for (int rowIndex = firstRow; rowIndex < firstRow + rowCount; rowIndex++)
        {
            script.Append("    (").AppendJoin(", ", table.Rows[rowIndex]).Append(')');
            script.AppendLine(rowIndex < firstRow + rowCount - 1 ? "," : ";");
        }
    }
}
