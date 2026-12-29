using System.Globalization;
using System.Text;
using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Encryption;
using DrUalcman.SampleDatabase.Showcase.Events;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Activity;

public static class ActivityStatements
{
    public const string MAIN_WAREHOUSE_CODE = "VLC";
    public const string SIMULATED_ORDER_CHANNEL = "online";

    public static IReadOnlyList<ShownStatement> Listen(ActivityDatabases databases, bool givesThePasswordOfStore = false)
    {
        List<ShownStatement> statements = [];
        if (databases.StoreDatabase == databases.WarehouseDatabase)
        {
            statements.Add(new ShownStatement($"Listen to the orders, the flagged reviews and the low stock of {databases.StoreDatabase}",
                InDatabase(databases.StoreDatabase,
                    $"LISTEN {ActivityChannels.ORDER_PLACED};{Environment.NewLine}LISTEN {ActivityChannels.REVIEW_FLAGGED};{Environment.NewLine}" +
                    $"LISTEN {ActivityChannels.LOW_STOCK};")));
        }
        else
        {
            bool listensToEvents = databases.Edition >= SampleCopyEdition.Marea;
            string whatStoreSends = listensToEvents
                ? $"the orders and the flagged reviews of {databases.StoreDatabase}, and to the data of the events it sends"
                : $"the orders and the flagged reviews of {databases.StoreDatabase}";
            statements.Add(new ShownStatement(
                givesThePasswordOfStore
                    ? $"Give the password of {databases.StoreDatabase} as a parameter, which LISTEN needs there, and listen to {whatStoreSends}"
                    : $"Listen to {whatStoreSends}",
                (givesThePasswordOfStore ? EncryptionStatements.OpenKeyLine(databases.StoreDatabase) + Environment.NewLine : string.Empty) +
                InDatabase(databases.StoreDatabase,
                    $"LISTEN {ActivityChannels.ORDER_PLACED};{Environment.NewLine}LISTEN {ActivityChannels.REVIEW_FLAGGED};" +
                    EventListenLines(databases.StoreDatabase, listensToEvents))));
            if (databases.WarehouseDatabase is not null)
            {
                statements.Add(new ShownStatement(
                    listensToEvents
                        ? $"Listen to the low stock of {databases.WarehouseDatabase}, and to the data of the events it sends, on the same session"
                        : $"Listen to the low stock of {databases.WarehouseDatabase}, on the same session",
                    InDatabase(databases.WarehouseDatabase, $"LISTEN {ActivityChannels.LOW_STOCK};" + EventListenLines(databases.WarehouseDatabase, listensToEvents))));
            }
        }
        return statements;
    }

    private static string EventListenLines(string databaseName, bool listensToEvents)
    {
        string listenLines = listensToEvents
            ? string.Concat(SampleEvents.SentFrom(databaseName).Select(sampleEvent => $"{Environment.NewLine}LISTEN EVENT {sampleEvent.Name};"))
            : string.Empty;
        return listenLines;
    }

    public static ShownStatement StopListening { get; } = new ShownStatement("Stop listening", "UNLISTEN *;");

    public static ShownStatement LastKeys(ActivityDatabases databases)
    {
        ShownStatement statement = new ShownStatement("The last key of the products, the customers and the reviews, from the index of each key",
            InDatabase(databases.StoreDatabase,
                "SELECT (SELECT MAX(Id) FROM Products) AS LastProduct, (SELECT MAX(Id) FROM Customers) AS LastCustomer, " +
                "(SELECT MAX(Id) FROM Reviews) AS LastReview;"));
        return statement;
    }

    public static ShownStatement ProductByKey(ActivityDatabases databases, long productId)
    {
        ShownStatement statement = new ShownStatement($"A product chosen at random by its key, {productId}, with its variants inside",
            InDatabase(databases.StoreDatabase, $"SELECT Id, Name, Price, Discontinued, Variants FROM Products WHERE Id = {Number(productId)};"));
        return statement;
    }

    public static ShownStatement StockOfSku(string warehouseDatabase, string sku)
    {
        ShownStatement statement = new ShownStatement($"The stock of {sku} in the main warehouse, {MAIN_WAREHOUSE_CODE}",
            InDatabase(warehouseDatabase,
                "SELECT StockItem.Sku AS Sku, Warehouse.Code AS Warehouse, Quantity, MinimumQuantity FROM Stock" + Environment.NewLine +
                $"WHERE Warehouse = (SELECT Id FROM Warehouses WHERE Code = {SqlTextLiteral.Quote(MAIN_WAREHOUSE_CODE)})" + Environment.NewLine +
                $"  AND StockItem = (SELECT Id FROM Items WHERE Sku = {SqlTextLiteral.Quote(sku)});"));
        return statement;
    }

    public static ShownStatement StockOfSkuIn(string warehouseDatabase, string sku, string warehouseCode)
    {
        ShownStatement statement = new ShownStatement($"The stock of {sku} in {warehouseCode}, as it is now",
            InDatabase(warehouseDatabase,
                "SELECT StockItem.Sku AS Sku, StockItem.Name AS ItemName, Warehouse.Code AS Warehouse, Quantity, MinimumQuantity FROM Stock" +
                Environment.NewLine + $"WHERE Warehouse = (SELECT Id FROM Warehouses WHERE Code = {SqlTextLiteral.Quote(warehouseCode)})" +
                Environment.NewLine + $"  AND StockItem = (SELECT Id FROM Items WHERE Sku = {SqlTextLiteral.Quote(sku)});"));
        return statement;
    }

    public static ShownStatement PlaceOrder(ActivityDatabases databases, long customerId, IReadOnlyList<SimulatedOrderLine> lines, DateTimeOffset placedAt,
        string whatItDoes)
    {
        StringBuilder linesJson = new StringBuilder();
        for (int linePosition = 0; linePosition < lines.Count; linePosition++)
        {
            SimulatedOrderLine line = lines[linePosition];
            if (linePosition > 0)
            {
                linesJson.Append(", ");
            }
            linesJson.Append(CultureInfo.InvariantCulture,
                $"{{\"Variant\": {Number(line.VariantId)}, \"Quantity\": {line.Quantity}, \"UnitPrice\": {line.UnitPrice.ToString("0.00", CultureInfo.InvariantCulture)}}}");
        }
        string placedAtText = placedAt.ToString("yyyy-MM-dd HH:mm:sszzz", CultureInfo.InvariantCulture);
        ShownStatement statement = new ShownStatement(whatItDoes,
            InDatabase(databases.StoreDatabase,
                $"INSERT INTO Orders {{\"Customer\": {Number(customerId)}, \"Channel\": \"{SIMULATED_ORDER_CHANNEL}\", \"PlacedAt\": \"{placedAtText}\", " +
                $"\"Lines\": [{linesJson}]}}" + Environment.NewLine + "RETURNING OrderNumber, Subtotal, Total;"));
        return statement;
    }

    public static ShownStatement FlagReview(ActivityDatabases databases, long reviewId)
    {
        ShownStatement statement = new ShownStatement($"Flag the review {reviewId}, chosen at random by its key, if it was not flagged yet",
            InDatabase(databases.StoreDatabase, $"UPDATE Reviews SET Flagged = TRUE WHERE Id = {Number(reviewId)} AND Flagged = FALSE RETURNING Id;"));
        return statement;
    }

    public static ShownStatement OrderByNumber(string storeDatabase, long orderNumber)
    {
        ShownStatement statement = new ShownStatement($"The order {orderNumber}, read by its number, with its customer and its lines nested",
            InDatabase(storeDatabase,
                "SELECT OrderNumber, Status, Channel, PlacedAt, Subtotal, Total, Customer, Lines FROM Orders" + Environment.NewLine +
                $"WHERE OrderNumber = {Number(orderNumber)};"));
        return statement;
    }

    public static ShownStatement ReviewByKey(string storeDatabase, long reviewId)
    {
        ShownStatement statement = new ShownStatement($"The review {reviewId}, read by its key, with its product and its customer",
            InDatabase(storeDatabase,
                "SELECT Id, Rating, Title, Body, Flagged, CreatedAt, Product.Sku AS ProductSku, Product.Name AS ProductName," + Environment.NewLine +
                $"       Customer.FirstName AS FirstName, Customer.LastName AS LastName FROM Reviews WHERE Id = {Number(reviewId)};"));
        return statement;
    }

    public static string InDatabase(string databaseName, string sql)
    {
        string sqlInTheDatabase = $"USE {databaseName};{Environment.NewLine}{sql}";
        return sqlInTheDatabase;
    }

    private static string Number(long number)
    {
        string numberText = number.ToString(CultureInfo.InvariantCulture);
        return numberText;
    }
}
