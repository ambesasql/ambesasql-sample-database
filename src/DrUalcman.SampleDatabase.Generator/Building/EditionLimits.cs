using DrUalcman.SampleDatabase.Generator.Options;

namespace DrUalcman.SampleDatabase.Generator.Building;

/// <summary>
/// What a database of each edition may hold, as the license counts it (33 Licencias): the tables, with the queues of the events, and the
/// size. Community allows 60 tables and 3 GB; the sample keeps itself under 2 GB, so that whoever tries it has room to grow. The paid
/// editions from Marea have no limit.
/// </summary>
public static class EditionLimits
{
    public const long COMMUNITY_SAMPLE_MAXIMUM_BYTES = 2L * 1024 * 1024 * 1024;

    public static int? MaximumTablesPerDatabase(SampleEdition edition)
    {
        int? maximumTables = edition switch
        {
            SampleEdition.Community => 60,
            SampleEdition.Remanso => 180,
            _ => null
        };
        return maximumTables;
    }

    public static long? MaximumBytesPerDatabase(SampleEdition edition) => edition == SampleEdition.Community ? COMMUNITY_SAMPLE_MAXIMUM_BYTES : null;
}
