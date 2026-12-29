namespace DrUalcman.SampleDatabase.Generator.Schema;

/// <summary>
/// A part of the model, with its own script in each edition (sql/&lt;edition&gt;/&lt;part&gt;.sql): the shop, the warehouse, what only
/// the single database of Community has (the work between the two parts that the paid editions do with jobs and events), and the
/// headquarters that Pleamar keeps on another server.
/// </summary>
public enum SchemaPart
{
    Store,
    Warehouse,
    DrUalcman,
    Headquarters
}
