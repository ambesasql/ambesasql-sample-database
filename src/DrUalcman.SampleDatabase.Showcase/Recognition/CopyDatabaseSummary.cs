namespace DrUalcman.SampleDatabase.Showcase.Recognition;

public sealed record CopyDatabaseSummary(string Name, string? Folder, string TablesAndSize, string BiggestTables, string? Note)
{
    public bool HasNote => !string.IsNullOrEmpty(Note);
}
