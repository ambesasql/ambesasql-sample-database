namespace DrUalcman.SampleDatabase.Showcase.Copies;

public static class SampleDatabaseNames
{
    public const string COMMUNITY_DATABASE = "DrUalcman";
    public const string STORE = "Store";
    public const string WAREHOUSE = "Warehouse";
    public const string HEADQUARTERS = "Headquarters";

    public static IReadOnlyList<string> All { get; } = [COMMUNITY_DATABASE, STORE, WAREHOUSE, HEADQUARTERS];

    public static string? Canonical(string databaseName)
    {
        string? canonicalName = All.FirstOrDefault(name => string.Equals(name, databaseName, StringComparison.OrdinalIgnoreCase));
        return canonicalName;
    }

    public static int RestoreOrderOf(string databaseName)
    {
        int restoreOrder = All.ToList().FindIndex(name => string.Equals(name, databaseName, StringComparison.OrdinalIgnoreCase));
        return restoreOrder;
    }
}
