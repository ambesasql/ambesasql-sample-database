using System.Globalization;

namespace DrUalcman.SampleDatabase.Showcase.TwoServers;

public sealed record HeadquartersTable(string Name, long? Rows, string? Comment)
{
    public string RowsText => Rows?.ToString("N0", CultureInfo.InvariantCulture) ?? "—";
}
