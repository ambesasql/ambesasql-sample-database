using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Recognition;

namespace DrUalcman.SampleDatabase.Showcase.Activity;

public sealed record ActivityDatabases(SampleCopyEdition Edition, string StoreDatabase, string? WarehouseDatabase)
{
    public bool HasWarehouse => WarehouseDatabase is not null;

    public static ActivityDatabases? Of(RecognizedCopy copy, CopyCatalog? catalog)
    {
        ActivityDatabases? activityDatabases = null;
        if (copy.IsSampleCopy && copy.Edition is SampleCopyEdition edition && catalog is not null)
        {
            if (edition == SampleCopyEdition.Community)
            {
                activityDatabases = new ActivityDatabases(edition, SampleDatabaseNames.COMMUNITY_DATABASE, SampleDatabaseNames.COMMUNITY_DATABASE);
            }
            else
            {
                string? warehouseDatabase = catalog.Database(SampleDatabaseNames.WAREHOUSE) is null ? null : SampleDatabaseNames.WAREHOUSE;
                activityDatabases = new ActivityDatabases(edition, SampleDatabaseNames.STORE, warehouseDatabase);
            }
        }
        return activityDatabases;
    }
}
