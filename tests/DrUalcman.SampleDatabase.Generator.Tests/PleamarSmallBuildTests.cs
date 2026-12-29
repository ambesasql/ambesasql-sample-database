using System.Text.Json;
using AmbesaSql.Entities.Sql;
using DrUalcman.SampleDatabase.Generator.Data;
using DrUalcman.SampleDatabase.Generator.Data.Generators;
using DrUalcman.SampleDatabase.Generator.Options;
using DrUalcman.SampleDatabase.Generator.Schema;

namespace DrUalcman.SampleDatabase.Generator.Tests;

public sealed class PleamarSmallBuildTests(PleamarSmallBuildFixture build) : IClassFixture<PleamarSmallBuildFixture>
{
    private const string LICENSE_VARIABLE = PleamarSmallBuildFixture.LICENSE_VARIABLE;
    private const string STORE = EditionDatabasePlans.STORE_DATABASE_NAME;
    private const string WAREHOUSE = EditionDatabasePlans.WAREHOUSE_DATABASE_NAME;
    private const string HEADQUARTERS = EditionDatabasePlans.HEADQUARTERS_DATABASE_NAME;
    private const string OPEN_THE_KEY_OF_STORE = $"ALTER DATABASE {STORE} OPEN KEY '{EditionDatabasePlans.STORE_PASSWORD_OF_PLEAMAR}';";
    private const string EXAMPLE_THAT_FAILS_WITHOUT_THE_PASSWORD = "01-encrypted-tables.sql";
    private static readonly string[] EncryptedTables = ["BankAccounts", "MedicalChecks", "PaymentCards", "Payrolls"];
    private static readonly string[] HeadquartersTables = ["DailySales", "TournamentEntrySummaries"];
    private readonly LicensedBuildEngine Engine = new LicensedBuildEngine(build);

    [FactWithLicense(LICENSE_VARIABLE)]
    public void TheBuildWritesTheCopyOfEachDatabase()
    {
        Assert.Equal(
            ["DrUalcman-Pleamar-Headquarters.zip", "DrUalcman-Pleamar-Store.zip", "DrUalcman-Pleamar-Warehouse.zip"],
            build.Reports.Select(report => Path.GetFileName(report.BackupFile)).Order(StringComparer.Ordinal));
        Assert.All(build.Reports, report => Assert.True(new FileInfo(report.BackupFile).Length > 0));
    }

    [FactWithLicense(LICENSE_VARIABLE)]
    public async Task EveryJobIsActive()
    {
        Dictionary<string, string> statusOfEachJob = await Engine.StatusOfEveryUserJobAsync([STORE, WAREHOUSE, HEADQUARTERS]);

        Assert.Equal(
            ["Store.CloseDailySales", "Store.MonthlyClosing", "Store.NightlyBackup", "Store.SundayFullBackup",
             "Warehouse.MorningReplenishment", "Warehouse.NightlyBackup", "Warehouse.SundayFullBackup"],
            statusOfEachJob.Keys.Order(StringComparer.Ordinal));
        Assert.All(statusOfEachJob, job => Assert.Equal("ACTIVE", job.Value));
    }

    [FactWithLicense(LICENSE_VARIABLE)]
    public async Task AnEncryptedTableIsReadOnlyWithThePasswordAndHasEveryGeneratedRow()
    {
        GeneratedDataSet dataSet = SampleDataGenerator.Generate(SampleScale.Small);
        IReadOnlyList<SqlStatementResult> withoutThePassword = await Engine.ExecuteAsync(STORE, "SELECT COUNT(*) AS Total FROM Payrolls");
        using JsonDocument encryptedTables = await Engine.QueryAsync(STORE,
            $"SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_CATALOG = '{STORE}' AND ENCRYPTED = 'YES'");

        Assert.False(withoutThePassword[^1].Succeeded);
        Assert.Equal(EncryptedTables,
            encryptedTables.RootElement.EnumerateArray().Select(table => table.GetProperty("TABLE_NAME").GetString()!).Order(StringComparer.Ordinal));
        foreach (string encryptedTable in EncryptedTables)
        {
            using JsonDocument count = await Engine.QueryAsync(STORE, $"{OPEN_THE_KEY_OF_STORE} SELECT COUNT(*) AS Total FROM {encryptedTable}");
            Assert.Equal(dataSet.Table(encryptedTable).Rows.Count, count.RootElement[0].GetProperty("total").GetInt32());
        }
    }

    [FactWithLicense(LICENSE_VARIABLE)]
    public async Task HeadquartersHasWhatStoreSentAndItsTwoLinksToTheOtherServer()
    {
        GeneratedDataSet dataSet = SampleDataGenerator.Generate(SampleScale.Small);
        using JsonDocument links = await Engine.QueryAsync(HEADQUARTERS,
            $"SELECT LINK_NAME, SOURCE_SERVER, STATUS FROM INFORMATION_SCHEMA.EVENT_LINKS WHERE LINK_CATALOG = '{HEADQUARTERS}'");

        Assert.Equal(["ReceiveDailySales", "ReceiveEntries"],
            links.RootElement.EnumerateArray().Select(link => link.GetProperty("LINK_NAME").GetString()!).Order(StringComparer.Ordinal));
        Assert.All(links.RootElement.EnumerateArray(), link => Assert.Equal("store-server:7151", link.GetProperty("SOURCE_SERVER").GetString()));
        Assert.All(links.RootElement.EnumerateArray(), link => Assert.Equal("NO SERVER", link.GetProperty("STATUS").GetString()));
        foreach (string headquartersTable in HeadquartersTables)
        {
            using JsonDocument count = await Engine.QueryAsync(HEADQUARTERS, $"SELECT COUNT(*) AS Total FROM {headquartersTable}");
            Assert.Equal(dataSet.Table(headquartersTable).Rows.Count, count.RootElement[0].GetProperty("total").GetInt32());
        }
    }

    [FactWithLicense(LICENSE_VARIABLE)]
    public async Task EveryExampleQueryGivesItsResultOnTheRestoredCopies()
    {
        await Engine.RestoreEveryCopyAsync();
        string[] exampleQueryFiles = Directory.GetFiles(Path.Combine(build.Options.SqlFolder, "pleamar", "queries"), "*.sql")
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.NotEmpty(exampleQueryFiles);
        foreach (string exampleQueryFile in exampleQueryFiles)
        {
            string exampleQueryName = Path.GetFileName(exampleQueryFile);
            string exampleQueryScript = File.ReadAllText(exampleQueryFile);
            IReadOnlyList<SqlStatementResult> results = await Engine.ExecuteAsync(STORE, exampleQueryScript);
            IReadOnlyList<SqlStatementResult> resultsThatMustSucceed = exampleQueryName == EXAMPLE_THAT_FAILS_WITHOUT_THE_PASSWORD
                ? results.Take(results.Count - 1).ToList()
                : results;

            Assert.All(resultsThatMustSucceed, result => Assert.True(result.Succeeded, $"{exampleQueryName}: {result.Message}"));
            Assert.All(results, result => Assert.DoesNotContain("Warning:", result.Message, StringComparison.Ordinal));
            ExampleQueryRowsAssertions.EveryStatementThatReadsReturnsRows(exampleQueryName, exampleQueryScript, resultsThatMustSucceed);
            if (exampleQueryName == EXAMPLE_THAT_FAILS_WITHOUT_THE_PASSWORD)
            {
                Assert.False(results[^1].Succeeded, $"{exampleQueryName}: the encrypted table was read without the password");
            }
        }
    }
}
