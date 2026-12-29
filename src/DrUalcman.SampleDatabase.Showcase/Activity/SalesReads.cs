using System.Globalization;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Activity;

public static class SalesReads
{
    public static ShownStatement MonthlySales(ActivityDatabases databases)
    {
        ShownStatement statement = new ShownStatement("The sales of each month and channel: MonthlySales, a materialized view refreshed by hand",
            ActivityStatements.InDatabase(databases.StoreDatabase,
                "REFRESH MATERIALIZED VIEW MonthlySales;" + Environment.NewLine +
                "SELECT SalesMonth, Channel, Orders, Sales FROM MonthlySales ORDER BY SalesMonth DESC, Channel FETCH FIRST 9 ROWS ONLY;"));
        return statement;
    }

    public static ShownStatement TopSellingProducts(ActivityDatabases databases, DateOnly today)
    {
        string from = today.AddYears(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string to = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        ShownStatement statement = new ShownStatement("The ten products sold most in the last twelve months: TopSellingProducts, a table function",
            ActivityStatements.InDatabase(databases.StoreDatabase, $"SELECT * FROM TopSellingProducts(DATE '{from}', DATE '{to}');"));
        return statement;
    }

    public static ShownStatement ProductRatings(ActivityDatabases databases)
    {
        ShownStatement statement = new ShownStatement("The best rated products: ProductRatings, a materialized view always up to date",
            ActivityStatements.InDatabase(databases.StoreDatabase,
                "SELECT r.Product, p.Name, r.Reviews, ROUND(r.Average, 2) AS Average" + Environment.NewLine +
                "FROM ProductRatings r" + Environment.NewLine +
                "JOIN Products p ON p.Id = r.Product" + Environment.NewLine +
                "WHERE r.Reviews >= 3" + Environment.NewLine +
                "ORDER BY r.Average DESC, r.Reviews DESC" + Environment.NewLine +
                "FETCH FIRST 10 ROWS ONLY;"));
        return statement;
    }

    public static string QueriesOfTheEdition(ActivityDatabases databases)
    {
        string edition = databases.Edition.ToString().ToLowerInvariant();
        string whereTheQueriesAre =
            $"The rest of what this copy brings is in the queries of sql/{edition}/queries/ of this repository, each with what it teaches, " +
            $"and the page site/{edition}.html lists them with their results.";
        return whereTheQueriesAre;
    }
}
