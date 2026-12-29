using System.Globalization;

namespace DrUalcman.SampleDatabase.Showcase.Recognition;

public sealed record DatabaseSize(long TableCount, long EventTables, long FileCount, long SizeBytes)
{
    private const double BYTES_PER_MEGABYTE = 1024d * 1024d;

    public string SizeText => (SizeBytes / BYTES_PER_MEGABYTE).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
}
