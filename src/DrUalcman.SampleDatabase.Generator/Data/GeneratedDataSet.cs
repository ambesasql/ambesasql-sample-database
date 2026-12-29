using DrUalcman.SampleDatabase.Generator.Options;
using DrUalcman.SampleDatabase.Generator.Schema;

namespace DrUalcman.SampleDatabase.Generator.Data;

/// <summary>Every generated table, in the order they are inserted: a table only points to tables before it.</summary>
public sealed class GeneratedDataSet
{
    private readonly List<GeneratedTable> GeneratedTables = new List<GeneratedTable>();

    public IReadOnlyList<GeneratedTable> Tables => GeneratedTables;

    public GeneratedTable AddTable(string tableName, SchemaPart schemaPart, params string[] columnNames) =>
        AddEditionTable(SampleEdition.Community, tableName, schemaPart, columnNames);

    public GeneratedTable AddEditionTable(SampleEdition firstEdition, string tableName, SchemaPart schemaPart, params string[] columnNames)
    {
        GeneratedTable generatedTable = new GeneratedTable(tableName, schemaPart, columnNames) { FirstEdition = firstEdition };
        GeneratedTables.Add(generatedTable);
        return generatedTable;
    }

    public GeneratedTable Table(string tableName) =>
        GeneratedTables.Single(generatedTable => string.Equals(generatedTable.TableName, tableName, StringComparison.OrdinalIgnoreCase));

    public IReadOnlyList<GeneratedTable> TablesOf(IReadOnlyList<SchemaPart> schemaParts, SampleEdition edition) =>
        GeneratedTables.Where(generatedTable => schemaParts.Contains(generatedTable.SchemaPart) && generatedTable.FirstEdition <= edition).ToList();
}
