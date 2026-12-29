using System.Text.Json;
using AmbesaSql.Entities.Sql;

namespace DrUalcman.SampleDatabase.Generator.Tests;

/// <summary>
/// An example that reads must show something: every statement of an example that returns rows returns at least one,
/// unless the example says why it may not (a line that starts with <see cref="MAY_RETURN_NO_ROWS_MARKER"/>).
/// </summary>
public static class ExampleQueryRowsAssertions
{
    public const string MAY_RETURN_NO_ROWS_MARKER = "-- May return no rows: ";

    public static void EveryStatementThatReadsReturnsRows(string exampleQueryName, string exampleQueryScript, IEnumerable<SqlStatementResult> results)
    {
        bool exampleSaysItMayReturnNoRows = exampleQueryScript.Split('\n')
            .Any(line => line.TrimStart().StartsWith(MAY_RETURN_NO_ROWS_MARKER, StringComparison.Ordinal));
        if (!exampleSaysItMayReturnNoRows)
        {
            foreach (SqlStatementResult result in results)
            {
                Assert.False(StatementReadsNoRows(result), $"{exampleQueryName}: this statement returned no rows: {result.Statement}");
            }
        }
    }

    public static bool StatementReadsNoRows(SqlStatementResult result)
    {
        bool readsNoRows = false;
        if (result.Succeeded && result.RowsJson is not null)
        {
            using JsonDocument rows = JsonDocument.Parse(result.RowsJson);
            readsNoRows = rows.RootElement.ValueKind == JsonValueKind.Array && rows.RootElement.GetArrayLength() == 0;
        }
        return readsNoRows;
    }
}
