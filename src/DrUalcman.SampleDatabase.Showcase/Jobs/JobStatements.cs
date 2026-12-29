using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Jobs;

public static class JobStatements
{
    public const int RUNS_SHOWN = 20;

    public static ShownStatement Jobs(IReadOnlyList<string> databaseNames)
    {
        string databaseList = string.Join(", ", databaseNames.Select(SqlTextLiteral.Quote));
        ShownStatement statement = new ShownStatement("The jobs of the copy, with their schedule, their next run and how the last one went",
            "SELECT JOB_CATALOG, JOB_NAME, SCHEDULE, STATUS, NEXT_RUN, LAST_STARTED, LAST_RESULT, LAST_ERROR, JOB_COMMENT, JOB_DEFINITION" +
            Environment.NewLine + "FROM INFORMATION_SCHEMA.JOBS" + Environment.NewLine +
            $"WHERE JOB_TYPE = 'USER' AND JOB_CATALOG IN ({databaseList})" + Environment.NewLine + "ORDER BY JOB_CATALOG, JOB_NAME;");
        return statement;
    }

    public static ShownStatement RunsOf(string databaseName, string jobName)
    {
        ShownStatement statement = new ShownStatement($"The log of {jobName}: its last {RUNS_SHOWN} runs, newest first",
            ActivityStatements.InDatabase(databaseName,
                "SELECT STARTED_AT, ENDED_AT, OUTCOME, ATTEMPT, ROWS_AFFECTED, ERROR FROM INFORMATION_SCHEMA.JOB_RUNS" + Environment.NewLine +
                $"WHERE JOB_NAME = {SqlTextLiteral.Quote(jobName)}" + Environment.NewLine +
                $"ORDER BY STARTED_AT DESC FETCH FIRST {RUNS_SHOWN} ROWS ONLY;"));
        return statement;
    }

    public static ShownStatement Explain(string databaseName, string jobName)
    {
        ShownStatement statement = new ShownStatement($"What {jobName} does and its next three runs, without running it",
            ActivityStatements.InDatabase(databaseName, $"EXPLAIN JOB {jobName};"));
        return statement;
    }

    public static ShownStatement StockBelowTheMinimumWithItsProduct(ActivityDatabases databases)
    {
        string warehouseDatabase = databases.WarehouseDatabase ?? databases.StoreDatabase;
        ShownStatement statement = new ShownStatement(
            $"Both databases together: what is below its minimum in the warehouses of {warehouseDatabase}, with its product from {databases.StoreDatabase}",
            ActivityStatements.InDatabase(databases.StoreDatabase,
                "SELECT w.Code AS WarehouseCode, i.Sku, p.Name AS Product, v.SizeCode, v.Color, s.Quantity, s.MinimumQuantity" + Environment.NewLine +
                "FROM Products p" + Environment.NewLine +
                "CROSS JOIN UNNEST(p.Variants) AS v" + Environment.NewLine +
                $"JOIN {warehouseDatabase}.Items i ON i.Sku = v.Sku" + Environment.NewLine +
                $"JOIN {warehouseDatabase}.Stock s ON s.StockItem.Id = i.Id" + Environment.NewLine +
                $"JOIN {warehouseDatabase}.Warehouses w ON w.Id = s.Warehouse.Id" + Environment.NewLine +
                "WHERE s.Quantity < s.MinimumQuantity" + Environment.NewLine +
                "ORDER BY w.Code, i.Sku" + Environment.NewLine +
                "FETCH FIRST 20 ROWS ONLY;"));
        return statement;
    }
}
