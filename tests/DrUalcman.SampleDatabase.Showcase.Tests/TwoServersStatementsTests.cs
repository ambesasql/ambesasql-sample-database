using DrUalcman.SampleDatabase.Generator.Options;
using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Statements;
using DrUalcman.SampleDatabase.Showcase.TwoServers;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

public sealed class TwoServersStatementsTests
{
    private const string FINGERPRINT = "59DDE398BAFD82A7A1C94CD16BD2BA6405BD0DA36596B842F6262F8588FD8EA1";

    [Fact]
    public void The_grants_and_the_links_written_in_the_program_are_those_of_the_files_of_Pleamar()
    {
        string pleamarFolder = Path.Combine(RepositoryFolderLocator.FindFrom(AppContext.BaseDirectory)!, "sql", "pleamar");
        string storeServerSql = File.ReadAllText(Path.Combine(pleamarFolder, "Store.Server.sql")).ReplaceLineEndings("\n");
        string automationOfHeadquarters = File.ReadAllText(Path.Combine(pleamarFolder, "Headquarters.Automation.sql")).ReplaceLineEndings("\n");

        Assert.Contains(TwoServersStatements.GRANTS_OF_STORE_SERVER_SQL, storeServerSql);
        Assert.Contains(TwoServersStatements.DAILY_SALES_LINK_SQL, automationOfHeadquarters);
        Assert.Contains(TwoServersStatements.ENTRIES_LINK_SQL, automationOfHeadquarters);
    }

    [Fact]
    public void The_grant_names_the_server_of_Headquarters_and_the_links_come_from_the_address_of_Store_with_its_certificate()
    {
        ShownStatement grant = TwoServersStatements.GrantTheEventsTo("hq-01");
        ShownStatement withCertificate = TwoServersStatements.RecreateLink(TwoServersStatements.ENTRIES_LINK, "shop.example.com:7151", FINGERPRINT);
        ShownStatement withoutCertificate = TwoServersStatements.RecreateLink(TwoServersStatements.DAILY_SALES_LINK, "shop.example.com:7151", " ");

        Assert.Equal(2, grant.Sql.Split("AT SERVER 'hq-01'").Length - 1);
        Assert.DoesNotContain("'headquarters'", grant.Sql);
        Assert.StartsWith($"USE Headquarters;{Environment.NewLine}DROP EVENT LINK IF EXISTS ReceiveEntries;{Environment.NewLine}CREATE EVENT LINK ReceiveEntries",
            withCertificate.Sql);
        Assert.Contains($"FROM 'shop.example.com:7151' CERTIFICATE '{FINGERPRINT}' DATABASE Store EVENT EntryConfirmed", withCertificate.Sql);
        Assert.Contains("FROM 'shop.example.com:7151' DATABASE Store EVENT DailySalesClosed", withoutCertificate.Sql);
        Assert.DoesNotContain("store-server", withCertificate.Sql + withoutCertificate.Sql);
    }

    [Theory]
    [InlineData(@"D:\Downloads", @"D:\Downloads\DrUalcman-Pleamar-Store.zip")]
    [InlineData(@"D:\Downloads\", @"D:\Downloads\DrUalcman-Pleamar-Store.zip")]
    [InlineData("/srv/copies", "/srv/copies/DrUalcman-Pleamar-Store.zip")]
    [InlineData("/srv/copies/", "/srv/copies/DrUalcman-Pleamar-Store.zip")]
    public void The_path_of_a_file_is_written_as_the_folder_the_server_sees(string folder, string expectedPath)
    {
        Assert.Equal(expectedPath, ServerSidePath.Combine(folder, "DrUalcman-Pleamar-Store.zip"));
    }
}
