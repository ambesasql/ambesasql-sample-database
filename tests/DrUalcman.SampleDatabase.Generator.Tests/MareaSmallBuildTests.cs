using System.Text.Json;
using DrUalcman.SampleDatabase.Generator.Schema;

namespace DrUalcman.SampleDatabase.Generator.Tests;

public sealed class MareaSmallBuildTests(MareaSmallBuildFixture build) : IClassFixture<MareaSmallBuildFixture>
{
    private const string LICENSE_VARIABLE = MareaSmallBuildFixture.LICENSE_VARIABLE;
    private const string STORE = EditionDatabasePlans.STORE_DATABASE_NAME;
    private const string WAREHOUSE = EditionDatabasePlans.WAREHOUSE_DATABASE_NAME;
    private static readonly string[] BothDatabases = [STORE, WAREHOUSE];
    private static readonly TimeSpan EventWait = TimeSpan.FromMinutes(1);
    private readonly LicensedBuildEngine Engine = new LicensedBuildEngine(build);

    [FactWithLicense(LICENSE_VARIABLE)]
    public void TheBuildWritesTheCopyOfEachDatabase()
    {
        Assert.Equal(
            ["DrUalcman-Marea-Store.zip", "DrUalcman-Marea-Warehouse.zip"],
            build.Reports.Select(report => Path.GetFileName(report.BackupFile)).Order(StringComparer.Ordinal));
        Assert.All(build.Reports, report => Assert.True(new FileInfo(report.BackupFile).Length > 0));
    }

    [FactWithLicense(LICENSE_VARIABLE)]
    public async Task EveryJobIsActiveAndEveryExpiryIsInPlace()
    {
        Dictionary<string, string> statusOfEachJob = await Engine.StatusOfEveryUserJobAsync(BothDatabases);
        using JsonDocument expiries = await Engine.QueryAsync(STORE,
            "SELECT JOB_NAME FROM INFORMATION_SCHEMA.JOBS WHERE JOB_TYPE = 'TTL' AND JOB_CATALOG = 'Store' AND STATUS = 'ACTIVE'");

        Assert.Equal(
            ["Store.MonthlyClosing", "Store.NightlyBackup", "Store.SundayFullBackup",
             "Warehouse.MorningReplenishment", "Warehouse.NightlyBackup", "Warehouse.SundayFullBackup"],
            statusOfEachJob.Keys.Order(StringComparer.Ordinal));
        Assert.All(statusOfEachJob, job => Assert.Equal("ACTIVE", job.Value));
        Assert.Equal(4, expiries.RootElement.GetArrayLength());
    }

    [FactWithLicense(LICENSE_VARIABLE)]
    public async Task TheFirstRunOfEveryJobEndsWithoutError()
    {
        Dictionary<string, string> resultOfEachJob =
            await Engine.ResultOfTheFirstRunOfEveryUserJobAsync(BothDatabases, Path.Combine(build.Options.OutputFolder, "job-backups"));

        Assert.Equal(6, resultOfEachJob.Count);
        Assert.All(resultOfEachJob, job => Assert.True(job.Value == "OK", $"{job.Key}: {job.Value}"));
    }

    [FactWithLicense(LICENSE_VARIABLE)]
    public async Task ANewOrderGoesToWarehouseAndComesBackWithoutAFailedEvent()
    {
        long variantWithStock = await VariantWithTheMostStockInTheMainWarehouseAsync();
        using JsonDocument placedOrder = await Engine.QueryAsync(STORE,
            $"INSERT INTO Orders (Customer, Channel, PlacedAt, Lines) VALUES (1, 'online', CURRENT_TIMESTAMP, [{{\"Variant\": {variantWithStock}, \"Quantity\": 1, \"UnitPrice\": 10}}]) RETURNING OrderNumber");
        long orderNumber = placedOrder.RootElement[0].GetProperty("orderNumber").GetInt64();

        bool reserved = await WaitUntilAsync(WAREHOUSE, $"SELECT Id FROM StockReservations WHERE OrderNumber = {orderNumber}");
        using JsonDocument shipment = await Engine.QueryAsync(WAREHOUSE,
            $"INSERT INTO Shipments (OrderNumber, Warehouse, Carrier, TrackingNumber, ShippedAt, Destination) " +
            $"VALUES ({orderNumber}, 1, 'Rapidex', 'RPX-TEST-0001', CURRENT_TIMESTAMP, ST_Point(-0.3763, 39.4699)) RETURNING Id");
        bool shipped = await WaitUntilAsync(STORE,
            $"SELECT o.Id FROM Orders o JOIN Surveys s ON s.SalesOrder = o.Id WHERE o.OrderNumber = {orderNumber} AND o.Status = 'shipped'");
        using JsonDocument failedInStore = await Engine.QueryAsync(STORE, "SELECT EVENT_NAME, ERROR FROM INFORMATION_SCHEMA.EVENT_LOG WHERE ACTION = 'FAILED'");
        using JsonDocument failedInWarehouse = await Engine.QueryAsync(WAREHOUSE, "SELECT EVENT_NAME, ERROR FROM INFORMATION_SCHEMA.EVENT_LOG WHERE ACTION = 'FAILED'");

        Assert.True(reserved, $"Warehouse did not reserve the order {orderNumber}: {failedInWarehouse.RootElement}");
        Assert.True(shipped, $"Store did not mark the order {orderNumber} as shipped: {failedInStore.RootElement}");
        Assert.Equal(0, failedInStore.RootElement.GetArrayLength());
        Assert.Equal(0, failedInWarehouse.RootElement.GetArrayLength());
    }

    [FactWithLicense(LICENSE_VARIABLE)]
    public async Task EveryExampleQueryGivesItsResultOnTheRestoredCopies()
    {
        await Engine.RestoreEveryCopyAsync();
        await Engine.RunEveryExampleQueryWithoutWarningAsync("marea", STORE, Path.Combine(build.Options.OutputFolder, "example-backups"));
    }

    private async Task<long> VariantWithTheMostStockInTheMainWarehouseAsync()
    {
        using JsonDocument item = await Engine.QueryAsync(WAREHOUSE,
            "SELECT i.Sku FROM Stock s JOIN Warehouses w ON s.Warehouse = w.Id JOIN Items i ON s.StockItem = i.Id " +
            "WHERE w.Code = 'VLC' ORDER BY s.Quantity DESC FETCH FIRST 1 ROW ONLY");
        string sku = item.RootElement[0].GetProperty("sku").GetString()!;
        using JsonDocument variant = await Engine.QueryAsync(STORE, $"SELECT Id FROM ProductVariants WHERE Sku = '{sku}'");
        long variantId = variant.RootElement[0].GetProperty("id").GetInt64();
        return variantId;
    }

    private async Task<bool> WaitUntilAsync(string databaseName, string query)
    {
        bool found = false;
        DateTime giveUpAt = DateTime.UtcNow + EventWait;
        while (!found && DateTime.UtcNow < giveUpAt)
        {
            await Task.Delay(TimeSpan.FromSeconds(1));
            using JsonDocument rows = await Engine.QueryAsync(databaseName, query);
            found = rows.RootElement.GetArrayLength() > 0;
        }
        return found;
    }
}
