using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.RowExpiry;

public static class RowExpiryStatements
{
    public const int PASSES_SHOWN = 20;

    public static ShownStatement TablesWithExpiry(IReadOnlyList<string> databaseNames)
    {
        string databaseList = DatabaseList(databaseNames);
        ShownStatement statement = new ShownStatement("The tables with row expiry, their rows now and the archive where TTL ... TO moves them",
            "SELECT TABLE_CATALOG, TABLE_NAME, ROW_COUNT, TTL_COLUMN, TTL_AFTER, TTL_TARGET FROM INFORMATION_SCHEMA.TABLES" + Environment.NewLine +
            $"WHERE TABLE_CATALOG IN ({databaseList}) AND (TTL_COLUMN IS NOT NULL" + Environment.NewLine +
            $"   OR TABLE_NAME IN (SELECT TTL_TARGET FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_CATALOG IN ({databaseList}) AND TTL_TARGET IS NOT NULL))" +
            Environment.NewLine + "ORDER BY TABLE_CATALOG, TABLE_NAME;");
        return statement;
    }

    public static ShownStatement Passes(IReadOnlyList<string> databaseNames)
    {
        ShownStatement statement = new ShownStatement("The pass of each row expiry: a job of type TTL named as its table",
            "SELECT JOB_CATALOG, JOB_NAME, SCHEDULE, STATUS, NEXT_RUN, LAST_STARTED, LAST_RESULT, LAST_ERROR FROM INFORMATION_SCHEMA.JOBS" +
            Environment.NewLine + $"WHERE JOB_TYPE = 'TTL' AND JOB_CATALOG IN ({DatabaseList(databaseNames)})" + Environment.NewLine +
            "ORDER BY JOB_CATALOG, JOB_NAME;");
        return statement;
    }

    public static ShownStatement PassesOf(string databaseName, string tableName)
    {
        ShownStatement statement = new ShownStatement($"The last {PASSES_SHOWN} passes of the row expiry of {tableName}, with the rows each one took away",
            ActivityStatements.InDatabase(databaseName,
                "SELECT STARTED_AT, ENDED_AT, OUTCOME, ROWS_AFFECTED, SKIPPED_ROWS, ERROR FROM INFORMATION_SCHEMA.JOB_RUNS" + Environment.NewLine +
                $"WHERE JOB_TYPE = 'TTL' AND JOB_NAME = {SqlTextLiteral.Quote(tableName)}" + Environment.NewLine +
                $"ORDER BY STARTED_AT DESC FETCH FIRST {PASSES_SHOWN} ROWS ONLY;"));
        return statement;
    }

    private static string DatabaseList(IReadOnlyList<string> databaseNames)
    {
        string databaseList = string.Join(", ", databaseNames.Select(SqlTextLiteral.Quote));
        return databaseList;
    }
}
