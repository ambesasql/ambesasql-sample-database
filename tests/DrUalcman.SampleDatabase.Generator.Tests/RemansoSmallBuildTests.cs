using System.Text.Json;
using AmbesaSql.Entities.Sql;
using DrUalcman.SampleDatabase.Generator.Schema;

namespace DrUalcman.SampleDatabase.Generator.Tests;

public sealed class RemansoSmallBuildTests(RemansoSmallBuildFixture build) : IClassFixture<RemansoSmallBuildFixture>
{
    private const string LICENSE_VARIABLE = RemansoSmallBuildFixture.LICENSE_VARIABLE;
    private const string STORE = EditionDatabasePlans.STORE_DATABASE_NAME;
    private const string WAREHOUSE = EditionDatabasePlans.WAREHOUSE_DATABASE_NAME;
    private static readonly string[] BothDatabases = [STORE, WAREHOUSE];
    private readonly LicensedBuildEngine Engine = new LicensedBuildEngine(build);

    [FactWithLicense(LICENSE_VARIABLE)]
    public void TheBuildWritesTheCopyOfEachDatabase()
    {
        Assert.Equal(
            ["DrUalcman-Remanso-Store.zip", "DrUalcman-Remanso-Warehouse.zip"],
            build.Reports.Select(report => Path.GetFileName(report.BackupFile)).Order(StringComparer.Ordinal));
        Assert.All(build.Reports, report => Assert.True(new FileInfo(report.BackupFile).Length > 0));
    }

    [FactWithLicense(LICENSE_VARIABLE)]
    public async Task EveryJobIsActive()
    {
        Dictionary<string, string> statusOfEachJob = await Engine.StatusOfEveryUserJobAsync(BothDatabases);

        Assert.Equal(
            ["Store.AnswerBackInStock", "Store.CleanOldSessions", "Store.MonthlyClosing", "Store.NightlyBackup", "Store.SendSurveys",
             "Store.SundayFullBackup", "Store.SyncItems", "Store.TakeStock",
             "Warehouse.MorningReplenishment", "Warehouse.NightlyBackup", "Warehouse.SundayFullBackup"],
            statusOfEachJob.Keys.Order(StringComparer.Ordinal));
        Assert.All(statusOfEachJob, job => Assert.Equal("ACTIVE", job.Value));
    }

    [FactWithLicense(LICENSE_VARIABLE)]
    public async Task TheFirstRunOfEveryJobEndsWithoutError()
    {
        long stockBefore = await MainWarehouseStockOfTheFirstVariantAsync();
        IReadOnlyList<SqlStatementResult> order = await Engine.ExecuteAsync(STORE,
            "INSERT INTO Orders (Customer, Channel, PlacedAt, Lines) VALUES (1, 'online', CURRENT_TIMESTAMP, [{\"Variant\": 1, \"Quantity\": 1, \"UnitPrice\": 10}])");
        Assert.All(order, result => Assert.True(result.Succeeded, result.Message));

        Dictionary<string, string> resultOfEachJob =
            await Engine.ResultOfTheFirstRunOfEveryUserJobAsync(BothDatabases, Path.Combine(build.Options.OutputFolder, "job-backups"));

        Assert.Equal(11, resultOfEachJob.Count);
        Assert.All(resultOfEachJob, job => Assert.True(job.Value == "OK", $"{job.Key}: {job.Value}"));
        Assert.Equal(Math.Max(stockBefore - 1, 0), await MainWarehouseStockOfTheFirstVariantAsync());
    }

    [FactWithLicense(LICENSE_VARIABLE)]
    public async Task EveryExampleQueryGivesItsResultOnTheRestoredCopies()
    {
        await Engine.RestoreEveryCopyAsync();
        await Engine.RunEveryExampleQueryWithoutWarningAsync("remanso", STORE, Path.Combine(build.Options.OutputFolder, "example-backups"));
    }

    private async Task<long> MainWarehouseStockOfTheFirstVariantAsync()
    {
        using JsonDocument stock = await Engine.QueryAsync(WAREHOUSE,
            "SELECT s.Quantity FROM Stock s JOIN Warehouses w ON s.Warehouse = w.Id JOIN Items i ON s.StockItem = i.Id " +
            "WHERE w.Code = 'VLC' AND i.Sku = (SELECT Sku FROM Store.ProductVariants WHERE Id = 1)");
        long quantity = stock.RootElement[0].GetProperty("quantity").GetInt64();
        return quantity;
    }
}
