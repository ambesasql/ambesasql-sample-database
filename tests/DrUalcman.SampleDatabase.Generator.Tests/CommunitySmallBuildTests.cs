using System.Text.Json;
using System.Text.RegularExpressions;
using AmbesaSql.Entities.Interfaces.SQL;
using AmbesaSql.Entities.Sql;
using DrUalcman.SampleDatabase.Generator.Building;
using DrUalcman.SampleDatabase.Generator.Data;
using DrUalcman.SampleDatabase.Generator.Data.Generators;
using DrUalcman.SampleDatabase.Generator.Options;
using DrUalcman.SampleDatabase.Generator.Schema;
using Microsoft.Extensions.DependencyInjection;

namespace DrUalcman.SampleDatabase.Generator.Tests;

public sealed class CommunitySmallBuildTests(CommunitySmallBuildFixture build) : IClassFixture<CommunitySmallBuildFixture>
{
    private const string DATABASE_NAME = EditionDatabasePlans.COMMUNITY_DATABASE_NAME;

    [Fact]
    public void TheBuildCreatesEveryTableOfTheSchemaScripts()
    {
        SampleDatabasePlan databasePlan = EditionDatabasePlans.For(SampleEdition.Community).Single();
        int scriptTableCount = new SchemaScriptCatalog(build.Options.SqlFolder)
            .ScriptFilesFor(SampleEdition.Community, databasePlan, SchemaScriptStage.Schema)
            .Sum(scriptFile => Regex.Matches(File.ReadAllText(scriptFile), @"^CREATE TABLE ", RegexOptions.Multiline).Count);

        DatabaseBuildReport report = Assert.Single(build.Reports);
        Assert.Equal(DATABASE_NAME, report.DatabaseName);
        Assert.Equal(scriptTableCount, report.Measures.TableCount);
        Assert.Equal(0, report.Measures.EventTableCount);
    }

    [Fact]
    public void TheBuildWritesItsCopyWithTheNameOfItsEditionAndDatabase()
    {
        DatabaseBuildReport report = Assert.Single(build.Reports);

        Assert.Equal(Path.Combine(build.Options.DownloadsFolder, "DrUalcman-Community-DrUalcman.zip"), report.BackupFile);
        Assert.True(new FileInfo(report.BackupFile).Length > 0);
    }

    [Fact]
    public async Task EveryRelationOfTheBuiltDatabaseReachesItsRow()
    {
        GeneratedDataSet dataSet = SampleDataGenerator.Generate(SampleScale.Small);

        Assert.Equal(dataSet.Table("Customers").Rows.Count, await CountAsync("SELECT COUNT(*) AS Total FROM Customers c JOIN Addresses a ON c.Address = a.Id JOIN Cities t ON a.City = t.Id JOIN Countries n ON t.Country = n.Code"));
        Assert.Equal(dataSet.Table("Clubs").Rows.Count, await CountAsync("SELECT COUNT(*) AS Total FROM Clubs c JOIN Addresses a ON c.Address = a.Id"));
        Assert.Equal(0, await CountAsync("SELECT COUNT(*) AS Total FROM Customers c LEFT JOIN Clubs k ON c.Club = k.Id WHERE c.Club IS NOT NULL AND k.Id IS NULL"));
        Assert.Equal(dataSet.Table("Employees").Rows.Count - 1, await CountAsync("SELECT COUNT(*) AS Total FROM Employees e JOIN Employees m ON e.Manager = m.Id"));
        Assert.Equal(dataSet.Table("Accounts").Rows.Count, await CountAsync("SELECT COUNT(*) AS Total FROM Accounts WHERE Customer IS NOT NULL OR Employee IS NOT NULL"));
    }

    [Fact]
    public async Task ThePublishedPasswordOfAnAccountMatchesItsHash()
    {
        Assert.Equal(1, await CountAsync($"SELECT COUNT(*) AS Total FROM Accounts WHERE Id = 3 AND PASSWORD_MATCHES(Secret, '{AccountsGenerator.PASSWORD_PREFIX}3', 'PBKDF2')"));
        Assert.Equal(0, await CountAsync($"SELECT COUNT(*) AS Total FROM Accounts WHERE Id = 3 AND PASSWORD_MATCHES(Secret, '{AccountsGenerator.PASSWORD_PREFIX}4', 'PBKDF2')"));
    }

    [Fact]
    public async Task TheTablesOfTheWholeModelReachTheirRows()
    {
        GeneratedDataSet dataSet = SampleDataGenerator.Generate(SampleScale.Small);

        Assert.Equal(dataSet.Table("OrderLines").Rows.Count, await CountAsync("SELECT COUNT(*) AS Total FROM Orders o CROSS JOIN UNNEST(o.Lines) AS l"));
        Assert.Equal(dataSet.Table("ProductVariants").Rows.Count, await CountAsync("SELECT COUNT(*) AS Total FROM Products p CROSS JOIN UNNEST(p.Variants) AS v"));
        Assert.Equal(dataSet.Table("TicketMessages").Rows.Count, await CountAsync("SELECT COUNT(*) AS Total FROM SupportTickets t CROSS JOIN UNNEST(t.Messages) AS m"));
        Assert.Equal(dataSet.Table("PurchaseOrderLines").Rows.Count, await CountAsync("SELECT COUNT(*) AS Total FROM PurchaseOrders o CROSS JOIN UNNEST(o.Lines) AS l"));
        Assert.Equal(dataSet.Table("Shipments").Rows.Count, await CountAsync("SELECT COUNT(*) AS Total FROM Shipments s JOIN Orders o ON o.OrderNumber = s.OrderNumber"));
        Assert.Equal(dataSet.Table("Stock").Rows.Count, await CountAsync("SELECT COUNT(*) AS Total FROM Stock s JOIN Items i ON s.StockItem = i.Id JOIN ProductVariants v ON v.Sku = i.Sku"));
        Assert.Equal(dataSet.Table("Bouts").Rows.Count, await CountAsync("SELECT COUNT(*) AS Total FROM Bouts b JOIN TournamentEntries w ON b.White = w.Id JOIN TournamentEntries u ON b.Blue = u.Id WHERE w.Tournament = u.Tournament"));
        Assert.Equal(0, await CountAsync("SELECT COUNT(*) AS Total FROM Orders WHERE Total <> Subtotal + ShippingCost"));
        Assert.Equal(OrdersGenerator.FIRST_ORDER_NUMBER, await CountAsync("SELECT MIN(OrderNumber) AS Total FROM Orders"));
        Assert.Equal(OrdersGenerator.FIRST_ORDER_NUMBER + dataSet.Table("Orders").Rows.Count - 1, await CountAsync("SELECT MAX(OrderNumber) AS Total FROM Orders"));
    }

    [Theory]
    [InlineData("INSERT INTO Accounts (Email, Secret, AccountType) VALUES ('nobody@example.com', 'judo-0', 'customer')", "either to a customer or to an employee")]
    [InlineData("INSERT INTO Orders (Customer, Channel, PlacedAt, Lines) VALUES (1, 'shop', CURRENT_TIMESTAMP, [{\"Variant\": 1, \"Quantity\": 1, \"UnitPrice\": 10}])", "needs its shop")]
    [InlineData("UPDATE OrderReturns SET Reason = 'defect' WHERE ExchangeVariant IS NOT NULL", "Only a return for the size")]
    [InlineData("UPDATE Bouts b JOIN TournamentEntries w ON w.Id = b.White SET b.Blue = w.Id WHERE b.Id = 1", "two different judokas")]
    [InlineData("UPDATE TournamentEntries e JOIN WeightCategories c ON c.Code = 'M-VETERAN+100' SET e.Category = c.Id WHERE e.Id = 1", "does not fit that category")]
    public async Task TheRulesOnTheKeysOfARowStopTheWriteThatBreaksThem(string writeThatBreaksARule, string partOfTheMessage)
    {
        IReadOnlyList<SqlStatementResult> results = await ExecuteAsync(writeThatBreaksARule);

        Assert.False(results[^1].Succeeded);
        Assert.Contains(partOfTheMessage, results[^1].Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheAutomationReactsToANewWrite()
    {
        IReadOnlyList<SqlStatementResult> results = await ExecuteAsync(
            "BEGIN;" +
            $"UPDATE Products SET Price = Price + 5 WHERE Sku = '{CatalogueGenerator.FLAGSHIP_SKU}';" +
            "SELECT COUNT(*) AS Total FROM PriceHistory;" +
            "SELECT Quantity AS Total FROM Stock s JOIN Warehouses w ON s.Warehouse = w.Id WHERE w.Code = 'VLC' AND s.StockItem = 1;" +
            "INSERT INTO Orders (Customer, Channel, PlacedAt, Lines) VALUES (1, 'online', CURRENT_TIMESTAMP, [{\"Variant\": 1, \"Quantity\": 1, \"UnitPrice\": 10}]);" +
            "SELECT Quantity AS Total FROM Stock s JOIN Warehouses w ON s.Warehouse = w.Id WHERE w.Code = 'VLC' AND s.StockItem = 1;" +
            "INSERT INTO Products (Sku, Name, Description, Category, Price, Details, Similarity, Variants, CreatedAt) VALUES ('JG-TEST-1', 'Test Judogi', 'A test', 2, 50, {\"material\": \"cotton\", \"weightGrams\": 1500}, VECTOR '[1,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0]', [{\"Sku\": \"JG-TEST-1-180-WHT\", \"SizeCode\": \"180\", \"Color\": \"white\", \"Barcode\": \"2999999999999\"}], CURRENT_TIMESTAMP);" +
            "SELECT WeightGrams AS Total FROM Items WHERE Sku = 'JG-TEST-1-180-WHT';" +
            "ROLLBACK;");

        Assert.All(results, result => Assert.True(result.Succeeded, result.Message));
        Assert.Equal(SampleDataGenerator.Generate(SampleScale.Small).Table("PriceHistory").Rows.Count + 1, FirstValue(results[3]));
        Assert.Equal(FirstValue(results[4]) - 1, FirstValue(results[6]));
        Assert.Equal(1500, FirstValue(results[8]));
    }

    [Fact]
    public async Task TheProceduresWriteWhatTheyPromise()
    {
        IReadOnlyList<SqlStatementResult> lineToReturn = await ExecuteAsync(
            "SELECT o.OrderNumber, l.Id AS LineId FROM Orders o CROSS JOIN UNNEST(o.Lines) AS l LEFT JOIN OrderReturns r ON r.Line = l.Id " +
            "WHERE o.Status = 'delivered' AND r.Id IS NULL ORDER BY o.OrderNumber FETCH FIRST 1 ROW ONLY");
        using JsonDocument lineRows = JsonDocument.Parse(lineToReturn[^1].RowsJson!);
        long orderNumber = lineRows.RootElement[0].GetProperty("orderNumber").GetInt64();
        long lineId = lineRows.RootElement[0].GetProperty("lineId").GetInt64();

        IReadOnlyList<SqlStatementResult> results = await ExecuteAsync(
            "BEGIN;" +
            $"CALL RequestReturn({orderNumber}, {lineId}, 'changed-mind', NULL, NULL);" +
            $"SELECT COUNT(*) AS Total FROM OrderReturns WHERE Line = {lineId} AND Status = 'requested';" +
            "SELECT COUNT(*) AS Total FROM PurchaseOrders;" +
            "CALL ReplenishStock('VLC', NULL);" +
            "SELECT COUNT(*) AS Total FROM PurchaseOrders;" +
            "SELECT COUNT(*) AS Total FROM Stock s JOIN Warehouses w ON s.Warehouse = w.Id WHERE w.Code = 'VLC' AND s.Quantity < s.MinimumQuantity;" +
            "ROLLBACK;");

        Assert.All(results, result => Assert.True(result.Succeeded, result.Message));
        Assert.Equal(1, FirstValue(results[3]));
        Assert.True(FirstValue(results[7]) > 0);
        Assert.Equal(FirstValue(results[4]) + FirstValue(results[7]), FirstValue(results[6]));
    }

    [Fact]
    public async Task EveryExampleQueryGivesItsResultOnTheRestoredCopy()
    {
        const string EXPECTED_FAILURE_MARKER = "-- The last statement fails with: ";
        const string BACKUP_FOLDER_OF_THE_EXAMPLES = @"C:\Backups";
        DatabaseBuildReport report = Assert.Single(build.Reports);
        string backupFolderOfTheTest = Path.Combine(build.Options.OutputFolder, "example-backups");
        Directory.CreateDirectory(backupFolderOfTheTest);

        IReadOnlyList<SqlStatementResult> restoreResults = await ExecuteWithoutDatabaseAsync(
            $"CLOSE DATABASE {DATABASE_NAME}; DROP DATABASE {DATABASE_NAME}; RESTORE DATABASE {DATABASE_NAME} FROM '{report.BackupFile}'");
        Assert.All(restoreResults, result => Assert.True(result.Succeeded, result.Message));

        string[] exampleQueryFiles = Directory.GetFiles(Path.Combine(build.Options.SqlFolder, "community", "queries"), "*.sql")
            .Order(StringComparer.Ordinal)
            .ToArray();
        Assert.NotEmpty(exampleQueryFiles);

        foreach (string exampleQueryFile in exampleQueryFiles)
        {
            string exampleQueryScript = File.ReadAllText(exampleQueryFile).Replace(BACKUP_FOLDER_OF_THE_EXAMPLES, backupFolderOfTheTest, StringComparison.Ordinal);
            string? expectedFailureLine = exampleQueryScript.Split('\n').Select(line => line.Trim()).FirstOrDefault(line => line.StartsWith(EXPECTED_FAILURE_MARKER, StringComparison.Ordinal));
            IReadOnlyList<SqlStatementResult> results = await ExecuteAsync(exampleQueryScript);
            string exampleQueryName = Path.GetFileName(exampleQueryFile);
            IEnumerable<SqlStatementResult> resultsThatMustSucceed = expectedFailureLine is null ? results : results.Take(results.Count - 1);

            Assert.All(resultsThatMustSucceed, result => Assert.True(result.Succeeded, $"{exampleQueryName}: {result.Message}"));
            Assert.All(results, result => Assert.DoesNotContain("Warning:", result.Message, StringComparison.Ordinal));
            ExampleQueryRowsAssertions.EveryStatementThatReadsReturnsRows(exampleQueryName, exampleQueryScript, resultsThatMustSucceed);
            if (expectedFailureLine is not null)
            {
                Assert.False(results[^1].Succeeded, $"{exampleQueryName}: the last statement had to fail");
                Assert.Contains(expectedFailureLine[EXPECTED_FAILURE_MARKER.Length..], results[^1].Message, StringComparison.Ordinal);
            }
        }
    }

    private async Task<IReadOnlyList<SqlStatementResult>> ExecuteWithoutDatabaseAsync(string script)
    {
        using IServiceScope engineScope = build.EngineServices.CreateScope();
        IReadOnlyList<SqlStatementResult> results = await engineScope.ServiceProvider.GetRequiredService<ISqlExecutor>()
            .ExecuteAsync(script, null);
        return results;
    }

    private async Task<IReadOnlyList<SqlStatementResult>> ExecuteAsync(string script)
    {
        using IServiceScope engineScope = build.EngineServices.CreateScope();
        IReadOnlyList<SqlStatementResult> results = await engineScope.ServiceProvider.GetRequiredService<ISqlExecutor>()
            .ExecuteAsync($"USE {DATABASE_NAME}; {script}", null);
        return results;
    }

    private static long FirstValue(SqlStatementResult result)
    {
        using JsonDocument rows = JsonDocument.Parse(result.RowsJson!);
        long value = rows.RootElement[0].EnumerateObject().Single().Value.GetInt64();
        return value;
    }

    private async Task<long> CountAsync(string query)
    {
        using IServiceScope engineScope = build.EngineServices.CreateScope();
        SqlScriptRunner runner = new SqlScriptRunner(engineScope.ServiceProvider.GetRequiredService<ISqlExecutor>());
        string rowsJson = await runner.QueryRowsJsonAsync($"USE {DATABASE_NAME}; {query}", query);
        using JsonDocument rows = JsonDocument.Parse(rowsJson);
        long total = rows.RootElement[0].EnumerateObject().Single().Value.GetInt64();
        return total;
    }
}
