using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Recognition;

public static class CatalogQueries
{
    public static ShownStatement Databases { get; } = new ShownStatement("The databases, their folders and whether they have an encryption key",
        "SELECT CATALOG_NAME, FOLDER, ENCRYPTION_KEY FROM INFORMATION_SCHEMA.SCHEMATA ORDER BY CATALOG_NAME;");

    public static ShownStatement Tables(string databaseName)
    {
        ShownStatement statement = new ShownStatement($"The tables of {databaseName}, with their rows counted from the index of the key",
            "SELECT TABLE_NAME, TABLE_TYPE, ROW_COUNT, ENCRYPTED, TTL_COLUMN FROM INFORMATION_SCHEMA.TABLES " +
            $"WHERE TABLE_CATALOG = {SqlTextLiteral.Quote(databaseName)} ORDER BY TABLE_NAME;");
        return statement;
    }

    public static ShownStatement Jobs(string databaseName)
    {
        ShownStatement statement = new ShownStatement($"The jobs and row expiries of {databaseName}",
            $"SELECT JOB_NAME, JOB_TYPE, STATUS, JOB_DEFINITION FROM INFORMATION_SCHEMA.JOBS WHERE JOB_CATALOG = {SqlTextLiteral.Quote(databaseName)} " +
            "ORDER BY JOB_NAME;");
        return statement;
    }

    public static ShownStatement Events(string databaseName)
    {
        ShownStatement statement = new ShownStatement($"The events that {databaseName} sends",
            $"SELECT EVENT_NAME, STATUS FROM INFORMATION_SCHEMA.EVENTS WHERE EVENT_CATALOG = {SqlTextLiteral.Quote(databaseName)} ORDER BY EVENT_NAME;");
        return statement;
    }

    public static ShownStatement EventLinks(string databaseName)
    {
        ShownStatement statement = new ShownStatement($"The events that {databaseName} receives",
            "SELECT LINK_NAME, STATUS, SOURCE_SERVER FROM INFORMATION_SCHEMA.EVENT_LINKS " +
            $"WHERE LINK_CATALOG = {SqlTextLiteral.Quote(databaseName)} ORDER BY LINK_NAME;");
        return statement;
    }

    public static ShownStatement Size(string databaseName)
    {
        ShownStatement statement = new ShownStatement($"The tables, files and size of {databaseName}",
            $"USE {databaseName};{Environment.NewLine}SELECT TABLE_COUNT, EVENT_TABLES, FILE_COUNT, SIZE_BYTES FROM INFORMATION_SCHEMA.DATABASE;");
        return statement;
    }
}
