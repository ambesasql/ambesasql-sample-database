using DrUalcman.SampleDatabase.Generator.Schema;

namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>
/// The tables of the system of the web shop: the audit trace of the history (the cancelled orders, the price changes and some account
/// changes), the open sessions, the requests of the last two months and the settings. The addresses of the requests are of the ranges kept
/// for documentation (RFC 5737).
/// </summary>
public static class WebSystemGenerator
{
    private static readonly string[] UserAgents =
        ["Mozilla/5.0 (Windows NT 10.0; Win64; x64)", "Mozilla/5.0 (Macintosh; Intel Mac OS X 14_5)", "Mozilla/5.0 (iPhone; CPU iPhone OS 18_1 like Mac OS X)",
         "Mozilla/5.0 (Linux; Android 15)", "Mozilla/5.0 (X11; Linux x86_64)"];

    private static readonly string[] RequestPaths =
        ["/", "/judogis", "/judogis/competition", "/belts", "/tatamis", "/cart", "/checkout", "/account", "/account/orders", "/search", "/tournaments",
         "/shops", "/help/sizes"];

    private static readonly string[] DocumentationAddressRanges = ["192.0.2.", "198.51.100.", "203.0.113."];

    public static void Generate(SampleGenerationContext context)
    {
        GenerateAuditLog(context);
        GenerateWebSessions(context);
        GenerateAccessLog(context);
        GenerateSettings(context);
    }

    private static void GenerateAuditLog(SampleGenerationContext context)
    {
        SampleRandom random = context.Random;
        GeneratedTable auditTable = context.DataSet.AddTable("AuditLog", SchemaPart.Store, "Id", "TableName", "RowKey", "Operation", "ChangedAt", "Details");
        List<(DateTimeOffset ChangedAt, string TableName, string RowKey, string Details)> entries = new List<(DateTimeOffset ChangedAt, string TableName, string RowKey, string Details)>();
        foreach (GeneratedOrder order in context.Orders.Where(order => order.Status == "cancelled"))
        {
            entries.Add((order.PlacedAt.AddHours(random.Between(1, 30)), "Orders", order.OrderNumber.ToString(),
                "{\"field\": \"Status\", \"from\": \"placed\", \"to\": \"cancelled\"}"));
        }
        foreach (GeneratedProduct product in context.Products)
        {
            foreach (GeneratedPriceChange priceChange in product.PriceChanges)
            {
                entries.Add((priceChange.ChangedAt, "Products", product.Sku,
                    "{\"field\": \"Price\", \"from\": " + SqlLiteral.Number(priceChange.OldPrice) + ", \"to\": " + SqlLiteral.Number(priceChange.NewPrice) + "}"));
            }
        }
        List<GeneratedAccount> clubAccounts = context.Accounts.Where(account => account.AccountType == "club").ToList();
        int accountPosition = 0;
        while (entries.Count < context.Volumes.AuditEntries && accountPosition < clubAccounts.Count)
        {
            DateTimeOffset changedAt = SampleCalendar.InstantIn("Europe/Madrid", random.DateBetween(SalesSeasons.FirstSalesDay, SampleCalendar.LastDay), random.TimeBetween(9, 19));
            entries.Add((changedAt, "Accounts", clubAccounts[accountPosition].Id.ToString(), "{\"field\": \"AccountType\", \"from\": \"customer\", \"to\": \"club\"}"));
            accountPosition++;
        }
        foreach ((DateTimeOffset changedAt, string tableName, string rowKey, string details) in entries.OrderBy(entry => entry.ChangedAt).Take(context.Volumes.AuditEntries))
        {
            auditTable.AddRow(SqlLiteral.Integer(auditTable.NextId), SqlLiteral.Text(tableName), SqlLiteral.Text(rowKey), SqlLiteral.Text("update"),
                SqlLiteral.Timestamp(changedAt), SqlLiteral.Json(details));
        }
    }

    private static void GenerateWebSessions(SampleGenerationContext context)
    {
        SampleRandom random = context.Random;
        GeneratedTable sessionsTable = context.DataSet.AddTable("WebSessions", SchemaPart.Store, "Id", "Account", "Token", "StartedAt", "LastUsedAt", "UserAgent");
        for (int sessionNumber = 0; sessionNumber < context.Volumes.WebSessions; sessionNumber++)
        {
            DateTimeOffset lastUsedAt = AfterSalesGenerator.LastInstant.AddMinutes(-random.Between(1, 45 * 24 * 60));
            sessionsTable.AddRow(
                SqlLiteral.Integer(sessionsTable.NextId),
                SqlLiteral.Integer(random.Pick(context.Accounts).Id),
                SqlLiteral.Guid(random.NextGuid()),
                SqlLiteral.Timestamp(lastUsedAt.AddMinutes(-random.Between(1, 600))),
                SqlLiteral.Timestamp(lastUsedAt),
                SqlLiteral.Text(random.Pick(UserAgents)));
        }
    }

    private static void GenerateAccessLog(SampleGenerationContext context)
    {
        SampleRandom random = context.Random;
        GeneratedTable accessTable = context.DataSet.AddTable("AccessLog", SchemaPart.Store, "Id", "Account", "RequestPath", "IpAddress", "StatusCode", "VisitedAt");
        List<DateTimeOffset> visits = new List<DateTimeOffset>();
        for (int visitNumber = 0; visitNumber < context.Volumes.AccessLogEntries; visitNumber++)
        {
            visits.Add(AfterSalesGenerator.LastInstant.AddSeconds(-random.Between(1, 60 * 24 * 3600)));
        }
        visits.Sort();
        foreach (DateTimeOffset visitedAt in visits)
        {
            string requestPath = random.Pick(RequestPaths);
            int statusCode = random.Chance(0.04) ? 404 : random.Chance(0.03) ? 302 : random.Chance(0.005) ? 500 : 200;
            accessTable.AddRow(
                SqlLiteral.Integer(accessTable.NextId),
                SqlLiteral.OptionalInteger(random.Chance(0.4) ? random.Pick(context.Accounts).Id : null),
                SqlLiteral.Text(statusCode == 404 ? requestPath + "/old-page" : requestPath),
                SqlLiteral.Text(random.Pick(DocumentationAddressRanges) + random.Between(1, 254)),
                SqlLiteral.Integer(statusCode),
                SqlLiteral.Timestamp(visitedAt.ToOffset(SampleCalendar.InstantIn("Europe/Madrid", DateOnly.FromDateTime(visitedAt.Date), new TimeOnly(12, 0)).Offset)));
        }
    }

    private static void GenerateSettings(SampleGenerationContext context)
    {
        GeneratedTable settingsTable = context.DataSet.AddTable("Settings", SchemaPart.Store, "Name", "Content");
        string[][] settings =
        [
            ["free_shipping_threshold", "{\"amount\": 60, \"currency\": \"EUR\", \"countries\": [\"es\"]}"],
            ["club_discount", "{\"percent\": 10}"],
            ["return_window", "{\"days\": 30}"],
            ["review_moderation", "{\"automatic\": true, \"flagWords\": [\"spam\", \"http\"]}"],
            ["low_stock_alert", "{\"channel\": \"low_stock\", \"enabled\": true}"],
            ["order_placed_alert", "{\"channel\": \"order_placed\", \"enabled\": true}"],
            ["session_lifetime", "{\"days\": 30}"],
            ["cart_lifetime", "{\"days\": 90}"],
            ["reservation_lifetime", "{\"hours\": 48}"],
            ["access_log_retention", "{\"days\": 60}"],
            ["main_warehouse", "{\"code\": \"VLC\"}"],
            ["currency", "{\"code\": \"EUR\", \"symbol\": \"€\"}"],
            ["languages", "[\"es\", \"en\", \"fr\", \"pt\", \"it\", \"de\"]"],
            ["default_language", "{\"code\": \"es\"}"],
            ["time_zone", "{\"name\": \"Europe/Madrid\"}"],
            ["support_email", "{\"address\": \"support@drualcman-enterprises.example\"}"],
            ["support_hours", "{\"from\": \"09:00\", \"to\": \"19:00\", \"days\": [\"monday\", \"tuesday\", \"wednesday\", \"thursday\", \"friday\"]}"],
            ["payment_methods", "[\"card\", \"paypal\", \"bizum\", \"transfer\"]"],
            ["carriers", "[\"Rapidex\", \"EuroParcel\", \"Mensajeros del Turia\"]"],
            ["invoice_prefix", "{\"prefix\": \"DRU\"}"],
            ["newsletter", "{\"enabled\": true, \"day\": \"thursday\"}"],
            ["size_guide_version", "{\"version\": 3}"],
            ["competition_rules", "{\"approvedForCompetition\": \"Details.approvedForCompetition\"}"],
            ["tournament_entry_deadline", "{\"daysBefore\": 3}"],
            ["max_cart_lines", "{\"lines\": 30}"],
            ["max_quantity_per_line", "{\"units\": 50}"],
            ["home_banner", "{\"title\": \"Back to the dojo\", \"months\": [1, 9]}"],
            ["maintenance_mode", "{\"enabled\": false}"],
            ["search_suggestions", "{\"enabled\": true, \"minimumLetters\": 3}"],
            ["analytics", "{\"enabled\": false}"]
        ];
        foreach (string[] setting in settings)
        {
            settingsTable.AddRow(SqlLiteral.Text(setting[0]), SqlLiteral.Json(setting[1]));
        }
    }
}
