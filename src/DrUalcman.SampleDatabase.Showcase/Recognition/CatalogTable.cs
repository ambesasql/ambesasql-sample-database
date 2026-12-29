namespace DrUalcman.SampleDatabase.Showcase.Recognition;

public sealed record CatalogTable(string Name, string TableType, long? RowCount, bool Encrypted, string? TtlColumn)
{
    public const string BASE_TABLE_TYPE = "BASE TABLE";

    public bool IsBaseTable => TableType == BASE_TABLE_TYPE;
}
