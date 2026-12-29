using DrUalcman.SampleDatabase.Generator.Options;

namespace DrUalcman.SampleDatabase.Generator.Schema;

/// <summary>
/// The databases of each edition (MODEL.md, section 5): Community has the whole model in one database, DrUalcman; the paid editions split it
/// in exactly two, Store and Warehouse; Pleamar gives Store a key for its encrypted tables and adds Headquarters, which goes on another server.
/// </summary>
public static class EditionDatabasePlans
{
    public const string COMMUNITY_DATABASE_NAME = "DrUalcman";
    public const string STORE_DATABASE_NAME = "Store";
    public const string WAREHOUSE_DATABASE_NAME = "Warehouse";
    public const string HEADQUARTERS_DATABASE_NAME = "Headquarters";
    public const string STORE_PASSWORD_OF_PLEAMAR = "DrUalcman-Judo-Sample-2026";

    public static IReadOnlyList<string> EveryDatabaseName { get; } =
        [COMMUNITY_DATABASE_NAME, STORE_DATABASE_NAME, WAREHOUSE_DATABASE_NAME, HEADQUARTERS_DATABASE_NAME];

    public static IReadOnlyList<SampleDatabasePlan> For(SampleEdition edition)
    {
        List<SampleDatabasePlan> databasePlans = new List<SampleDatabasePlan>();
        if (edition == SampleEdition.Community)
        {
            databasePlans.Add(new SampleDatabasePlan(COMMUNITY_DATABASE_NAME, [SchemaPart.Store, SchemaPart.Warehouse, SchemaPart.DrUalcman]));
        }
        else if (edition == SampleEdition.Pleamar)
        {
            databasePlans.Add(new SampleDatabasePlan(STORE_DATABASE_NAME, [SchemaPart.Store], STORE_PASSWORD_OF_PLEAMAR));
            databasePlans.Add(new SampleDatabasePlan(WAREHOUSE_DATABASE_NAME, [SchemaPart.Warehouse]));
            databasePlans.Add(new SampleDatabasePlan(HEADQUARTERS_DATABASE_NAME, [SchemaPart.Headquarters]));
        }
        else
        {
            databasePlans.Add(new SampleDatabasePlan(STORE_DATABASE_NAME, [SchemaPart.Store]));
            databasePlans.Add(new SampleDatabasePlan(WAREHOUSE_DATABASE_NAME, [SchemaPart.Warehouse]));
        }
        return databasePlans;
    }
}
