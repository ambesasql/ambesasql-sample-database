namespace DrUalcman.SampleDatabase.Generator.Building;

/// <summary>What a built database holds, from INFORMATION_SCHEMA.DATABASE: its tables, the tables of its event queues, its files and its size.</summary>
public sealed record DatabaseMeasures(int TableCount, int EventTableCount, long FileCount, long SizeBytes)
{
    public int CountedTables => TableCount + EventTableCount;
}
