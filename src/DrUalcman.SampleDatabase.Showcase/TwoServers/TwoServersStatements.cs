using System.Globalization;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.TwoServers;

public static class TwoServersStatements
{
    public const string SERVER_NAME_OF_HEADQUARTERS_IN_THE_COPY = "headquarters";
    public const string STORE_SERVER_ADDRESS_IN_THE_COPY = "store-server:7151";
    public const string DAILY_SALES_LINK = "ReceiveDailySales";
    public const string ENTRIES_LINK = "ReceiveEntries";
    public const string DAILY_SALES_CLOSED = "DailySalesClosed";
    public const string ENTRY_CONFIRMED = "EntryConfirmed";
    public const string ALERT_CHANNEL = "event_alerts";
    public const string DAILY_SALES_TABLE = "DailySales";
    public const string ENTRY_SUMMARIES_TABLE = "TournamentEntrySummaries";
    public const string ON_THE_SERVER_OF_STORE = "On the server of Store: ";
    public const string ON_THE_SERVER_OF_HEADQUARTERS = "On the server of Headquarters: ";

    public const string GRANTS_OF_STORE_SERVER_SQL =
        "USE Store;\n" +
        "GRANT SELECT ON EVENT DailySalesClosed TO DATABASE Headquarters AT SERVER 'headquarters'\n" +
        "    PASSWORD 'Judo-Daily-Sales-Link-2026' ALERT NOTIFY event_alerts;\n" +
        "GRANT SELECT ON EVENT EntryConfirmed TO DATABASE Headquarters AT SERVER 'headquarters'\n" +
        "    PASSWORD 'Judo-Tournament-Entries-Link-2026' ALERT NOTIFY event_alerts;";

    public const string DAILY_SALES_LINK_SQL =
        "CREATE EVENT LINK ReceiveDailySales\n" +
        "FROM 'store-server:7151' DATABASE Store EVENT DailySalesClosed\n" +
        "PASSWORD 'Judo-Daily-Sales-Link-2026' ALERT NOTIFY event_alerts\n" +
        "AS MERGE INTO DailySales d\n" +
        "   USING (SELECT j.SalesDay, j.Shop, j.Channel, j.Orders, j.Sales\n" +
        "          FROM JSON_TABLE(@data, '$[*]' COLUMNS (\n" +
        "              SalesDay DATE PATH '$.salesDay',\n" +
        "              Shop TEXT PATH '$.shop',\n" +
        "              Channel TEXT PATH '$.channel',\n" +
        "              Orders NUMBER:0 PATH '$.orders',\n" +
        "              Sales NUMBER:2 PATH '$.sales')) AS j) AS s\n" +
        "   ON d.SalesDay = s.SalesDay AND d.Shop = s.Shop AND d.Channel = s.Channel\n" +
        "   WHEN MATCHED THEN UPDATE SET Orders = s.Orders, Sales = s.Sales, ReceivedAt = CURRENT_TIMESTAMP\n" +
        "   WHEN NOT MATCHED THEN INSERT (SalesDay, Shop, Channel, Orders, Sales, ReceivedAt)\n" +
        "       VALUES (s.SalesDay, s.Shop, s.Channel, s.Orders, s.Sales, CURRENT_TIMESTAMP);";

    public const string ENTRIES_LINK_SQL =
        "CREATE EVENT LINK ReceiveEntries\n" +
        "FROM 'store-server:7151' DATABASE Store EVENT EntryConfirmed\n" +
        "PASSWORD 'Judo-Tournament-Entries-Link-2026' ALERT NOTIFY event_alerts\n" +
        "AS MERGE INTO TournamentEntrySummaries t\n" +
        "   USING (SELECT j.TournamentName, j.Category, j.Entries, j.Clubs\n" +
        "          FROM JSON_TABLE(@data, '$[*]' COLUMNS (\n" +
        "              TournamentName TEXT PATH '$.tournamentName',\n" +
        "              Category TEXT PATH '$.category',\n" +
        "              Entries NUMBER:0 PATH '$.entries',\n" +
        "              Clubs NUMBER:0 PATH '$.clubs')) AS j) AS s\n" +
        "   ON t.TournamentName = s.TournamentName AND t.Category = s.Category\n" +
        "   WHEN MATCHED THEN UPDATE SET Entries = s.Entries, Clubs = s.Clubs, UpdatedAt = CURRENT_TIMESTAMP\n" +
        "   WHEN NOT MATCHED THEN INSERT (TournamentName, Category, Entries, Clubs, UpdatedAt)\n" +
        "       VALUES (s.TournamentName, s.Category, s.Entries, s.Clubs, CURRENT_TIMESTAMP);";

    public static IReadOnlyList<string> LinksOfHeadquarters { get; } = [DAILY_SALES_LINK, ENTRIES_LINK];

    public static ShownStatement GrantTheEventsTo(string serverNameOfHeadquarters)
    {
        string sql = GRANTS_OF_STORE_SERVER_SQL
            .Replace($"AT SERVER '{SERVER_NAME_OF_HEADQUARTERS_IN_THE_COPY}'", $"AT SERVER {SqlTextLiteral.Quote(serverNameOfHeadquarters)}", StringComparison.Ordinal)
            .Replace("\n", Environment.NewLine, StringComparison.Ordinal);
        ShownStatement statement = new ShownStatement(
            ON_THE_SERVER_OF_STORE + $"give {DAILY_SALES_CLOSED} and {ENTRY_CONFIRMED} to Headquarters on the server named " +
            $"'{serverNameOfHeadquarters}', as sql/pleamar/Store.Server.sql says", sql);
        return statement;
    }

    public static ShownStatement RecreateLink(string linkName, string storeServerAddress, string? storeServerFingerprint)
    {
        string linkSql = linkName == DAILY_SALES_LINK ? DAILY_SALES_LINK_SQL : ENTRIES_LINK_SQL;
        string certificate = string.IsNullOrWhiteSpace(storeServerFingerprint) ? string.Empty : $" CERTIFICATE {SqlTextLiteral.Quote(storeServerFingerprint.Trim())}";
        string createSql = linkSql.Replace($"FROM '{STORE_SERVER_ADDRESS_IN_THE_COPY}'", $"FROM {SqlTextLiteral.Quote(storeServerAddress.Trim())}{certificate}",
            StringComparison.Ordinal);
        string sql = ActivityStatements.InDatabase(SampleDatabaseNames.HEADQUARTERS,
            $"DROP EVENT LINK IF EXISTS {linkName};\n{createSql}".Replace("\n", Environment.NewLine, StringComparison.Ordinal));
        ShownStatement statement = new ShownStatement(
            ON_THE_SERVER_OF_HEADQUARTERS + $"create {linkName} again, from Store on {storeServerAddress.Trim()}" +
            (certificate.Length > 0 ? ", trusting only its certificate" : ", trusting the certificates this server trusts"), sql);
        return statement;
    }

    public static ShownStatement TablesOfHeadquarters { get; } = new ShownStatement(
        ON_THE_SERVER_OF_HEADQUARTERS + "the tables of Headquarters with their rows, from the catalog",
        "SELECT TABLE_NAME, ROW_COUNT, TABLE_COMMENT FROM INFORMATION_SCHEMA.TABLES" + Environment.NewLine +
        $"WHERE TABLE_CATALOG = {SqlTextLiteral.Quote(SampleDatabaseNames.HEADQUARTERS)} ORDER BY TABLE_NAME;");

    public static ShownStatement LinksOfHeadquartersStatement { get; } = new ShownStatement(
        ON_THE_SERVER_OF_HEADQUARTERS + "the links of Headquarters: from which server, database and event, their state and what waits for their logic",
        "SELECT LINK_NAME, SOURCE_SERVER, SOURCE_DATABASE, SOURCE_EVENT, STATUS, RECEIVED FROM INFORMATION_SCHEMA.EVENT_LINKS" + Environment.NewLine +
        $"WHERE LINK_CATALOG = {SqlTextLiteral.Quote(SampleDatabaseNames.HEADQUARTERS)} ORDER BY LINK_NAME;");

    public static ShownStatement TournamentAndLastCustomer { get; } = new ShownStatement(
        ON_THE_SERVER_OF_STORE + "the last tournament and the last key of the customers",
        ActivityStatements.InDatabase(SampleDatabaseNames.STORE,
            "SELECT (SELECT Id FROM Tournaments ORDER BY StartsOn DESC, Id DESC FETCH FIRST 1 ROW ONLY) AS Tournament," + Environment.NewLine +
            "       (SELECT MAX(Id) FROM Customers) AS LastCustomer;"));

    public static ShownStatement AthleteWhoFits(long tournamentId, long customerId)
    {
        ShownStatement statement = new ShownStatement(
            ON_THE_SERVER_OF_STORE + $"the customer {Number(customerId)}, chosen at random by its key, with the category where the athlete fits, if not entered yet",
            ActivityStatements.InDatabase(SampleDatabaseNames.STORE,
                "SELECT c.Id AS Athlete, c.Club.Id AS Club, t.Id AS Tournament, t.Name AS TournamentName, t.EntryFee AS Fee," + Environment.NewLine +
                "       WeightCategoryOf(c.Gender, c.BirthDate, c.WeightKg, t.StartsOn) AS Category," + Environment.NewLine +
                "       (SELECT Code FROM WeightCategories WHERE Id = WeightCategoryOf(c.Gender, c.BirthDate, c.WeightKg, t.StartsOn)) AS CategoryCode" +
                Environment.NewLine +
                "FROM Customers c, Tournaments t" + Environment.NewLine +
                $"WHERE c.Id = {Number(customerId)} AND t.Id = {Number(tournamentId)} AND c.WeightKg IS NOT NULL" + Environment.NewLine +
                "  AND NOT EXISTS (SELECT 1 FROM TournamentEntries e WHERE e.Tournament.Id = t.Id AND e.Athlete.Id = c.Id);"));
        return statement;
    }

    public static ShownStatement EnterTheAthlete(TournamentEntryToMake entry)
    {
        string club = entry.ClubId is long clubId ? Number(clubId) : "NULL";
        ShownStatement statement = new ShownStatement(
            ON_THE_SERVER_OF_STORE + $"enter the athlete {Number(entry.AthleteId)} in {entry.TournamentName}, category {entry.CategoryCode}: the trigger " +
            $"TournamentEntries_send_confirmed sends {ENTRY_CONFIRMED}",
            ActivityStatements.InDatabase(SampleDatabaseNames.STORE,
                "INSERT INTO TournamentEntries (Tournament, Athlete, Category, Club, Fee, EnteredAt)" + Environment.NewLine +
                $"VALUES ({Number(entry.TournamentId)}, {Number(entry.AthleteId)}, {Number(entry.CategoryId)}, {club}, " +
                $"{entry.Fee.ToString("0.00", CultureInfo.InvariantCulture)}, CURRENT_TIMESTAMP)" + Environment.NewLine +
                "RETURNING Id, EnteredAt;"));
        return statement;
    }

    public static ShownStatement SummaryOf(string tournamentName, string categoryCode)
    {
        ShownStatement statement = new ShownStatement(
            ON_THE_SERVER_OF_HEADQUARTERS + $"the summary of {tournamentName}, category {categoryCode}, that the link {ENTRIES_LINK} keeps",
            ActivityStatements.InDatabase(SampleDatabaseNames.HEADQUARTERS,
                $"SELECT TournamentName, Category, Entries, Clubs, UpdatedAt FROM {ENTRY_SUMMARIES_TABLE}" + Environment.NewLine +
                $"WHERE TournamentName = {SqlTextLiteral.Quote(tournamentName)} AND Category = {SqlTextLiteral.Quote(categoryCode)};"));
        return statement;
    }

    public static ShownStatement ListenToTheAlertsOfHeadquarters { get; } = new ShownStatement(
        ON_THE_SERVER_OF_HEADQUARTERS + $"listen to {ALERT_CHANNEL}, where the server tells how the queue of each link is",
        ActivityStatements.InDatabase(SampleDatabaseNames.HEADQUARTERS, $"LISTEN {ALERT_CHANNEL};"));

    private static string Number(long number)
    {
        string numberText = number.ToString(CultureInfo.InvariantCulture);
        return numberText;
    }
}
