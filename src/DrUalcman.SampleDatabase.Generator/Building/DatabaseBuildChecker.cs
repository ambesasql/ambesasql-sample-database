using System.Text.Json;
using DrUalcman.SampleDatabase.Generator.Data;
using DrUalcman.SampleDatabase.Generator.Options;

namespace DrUalcman.SampleDatabase.Generator.Building;

/// <summary>
/// Checks a built database: right after its data, before the automation (row expiry deletes and moves rows from Marea on), that every
/// generated table has all its rows; and before it is copied, that the tables and the size fit in the edition, as the license counts them.
/// </summary>
public sealed class DatabaseBuildChecker(SqlScriptRunner runner)
{
    public async Task CheckEveryRowAsync(string databaseName, IReadOnlyList<GeneratedTable> generatedTables)
    {
        foreach (GeneratedTable generatedTable in generatedTables)
        {
            string rowsJson = await runner.QueryRowsJsonAsync($"USE {databaseName}; SELECT COUNT(*) AS Total FROM {generatedTable.TableName}",
                $"Counting the rows of {databaseName}.{generatedTable.TableName}");
            long storedRows = FirstRowValue(rowsJson, "Total").GetInt64();
            if (storedRows != generatedTable.Rows.Count)
            {
                throw new GeneratorCheckException($"{databaseName}.{generatedTable.TableName} has {storedRows} rows, but {generatedTable.Rows.Count} were generated.");
            }
        }
    }

    public async Task<DatabaseMeasures> MeasureWithinTheEditionAsync(SampleEdition edition, string databaseName)
    {
        string measuresJson = await runner.QueryRowsJsonAsync(
            $"USE {databaseName}; SELECT TABLE_COUNT, EVENT_TABLES, FILE_COUNT, SIZE_BYTES FROM INFORMATION_SCHEMA.DATABASE",
            $"Measuring {databaseName}");
        DatabaseMeasures measures = new DatabaseMeasures(
            FirstRowValue(measuresJson, "TABLE_COUNT").GetInt32(),
            FirstRowValue(measuresJson, "EVENT_TABLES").GetInt32(),
            FirstRowValue(measuresJson, "FILE_COUNT").GetInt64(),
            FirstRowValue(measuresJson, "SIZE_BYTES").GetInt64());
        int? maximumTables = EditionLimits.MaximumTablesPerDatabase(edition);
        if (maximumTables is not null && measures.CountedTables > maximumTables)
        {
            throw new GeneratorCheckException($"{databaseName} has {measures.CountedTables} tables as the license counts them; {edition} allows {maximumTables}.");
        }
        long? maximumBytes = EditionLimits.MaximumBytesPerDatabase(edition);
        if (maximumBytes is not null && measures.SizeBytes > maximumBytes)
        {
            throw new GeneratorCheckException($"{databaseName} takes {measures.SizeBytes} bytes; the {edition} sample keeps under {maximumBytes}.");
        }
        return measures;
    }

    private static JsonElement FirstRowValue(string rowsJson, string columnName)
    {
        using JsonDocument rows = JsonDocument.Parse(rowsJson);
        JsonElement value = rows.RootElement[0].EnumerateObject()
            .Single(property => string.Equals(property.Name.Replace("_", ""), columnName.Replace("_", ""), StringComparison.OrdinalIgnoreCase))
            .Value.Clone();
        return value;
    }
}
