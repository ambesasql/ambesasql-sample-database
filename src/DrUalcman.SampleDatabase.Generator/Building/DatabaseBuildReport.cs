namespace DrUalcman.SampleDatabase.Generator.Building;

/// <summary>What the build of one database left: its rows, what it measures, its copy and how long each step took.</summary>
public sealed record DatabaseBuildReport(string DatabaseName, int RowCount, DatabaseMeasures Measures, string BackupFile, TimeSpan SchemaTime,
    TimeSpan DataTime, TimeSpan BackupTime);
