using DrUalcman.SampleDatabase.Generator.Options;
using DrUalcman.SampleDatabase.Generator.Schema;

namespace DrUalcman.SampleDatabase.Generator.Data;

/// <summary>
/// The rows of one table, as SQL literals in the order of its columns, and the part of the model it belongs to. A table with an Id gets it
/// written, one after another from 1, so the other tables can point to a row by its position and the data is the same in every run.
/// </summary>
public sealed class GeneratedTable(string tableName, SchemaPart schemaPart, IReadOnlyList<string> columnNames)
{
    public const int DEFAULT_ROWS_PER_TRANSACTION = 2000;

    private readonly List<IReadOnlyList<string>> GeneratedRows = new List<IReadOnlyList<string>>();

    /// <summary>
    /// How many rows the builder writes in one transaction. A table whose rows are slow to write (a PBKDF2 hash each) asks for fewer, so that
    /// no transaction reaches the five minutes after which the engine rolls it back.
    /// </summary>
    public int RowsPerTransaction { get; set; } = DEFAULT_ROWS_PER_TRANSACTION;

    public string TableName { get; } = tableName;

    public SchemaPart SchemaPart { get; } = schemaPart;

    /// <summary>The first edition whose databases hold the table: the encrypted tables and Headquarters are only in Pleamar.</summary>
    public SampleEdition FirstEdition { get; init; } = SampleEdition.Community;

    public IReadOnlyList<string> ColumnNames { get; } = columnNames;

    public IReadOnlyList<IReadOnlyList<string>> Rows => GeneratedRows;

    public int NextId => GeneratedRows.Count + 1;

    public void AddRow(params string[] values)
    {
        if (values.Length != ColumnNames.Count)
        {
            throw new InvalidOperationException($"A row of {TableName} has {values.Length} values for {ColumnNames.Count} columns.");
        }
        GeneratedRows.Add(values);
    }
}
