namespace DrUalcman.SampleDatabase.Showcase.Recognition;

public static class WorkBetweenDatabases
{
    public static IReadOnlyList<WorkBetweenDatabasesRow> Rows { get; } =
    [
        new WorkBetweenDatabasesRow("A new variant reaches Items", "Trigger ProductVariants_item", "Job SyncItems with database.table", "Event VariantAdded",
            "As Marea"),
        new WorkBetweenDatabasesRow("A sale takes the stock", "Trigger OrderLines_take_stock", "Job TakeStock, writing Warehouse.Stock every five minutes",
            "Event OrderPlaced, which reserves it in StockReservations", "As Marea"),
        new WorkBetweenDatabasesRow("A shipped order opens its survey", "Inserted by the generator", "Job SendSurveys, reading Warehouse.Shipments",
            "Event OrderShipped", "As Marea"),
        new WorkBetweenDatabasesRow("Stock comes back for an alert", "Query by hand", "Job AnswerBackInStock", "Event StockReceived and NOTIFY", "As Marea"),
        new WorkBetweenDatabasesRow("Old sessions, carts and reservations go", "DELETE by hand", "Job CleanOldSessions",
            "TTL (and TTL ... TO for the access log)", "As Marea"),
        new WorkBetweenDatabasesRow("The monthly closing", "Query by hand", "Job MonthlyClosing", "As Remanso", "As Remanso"),
        new WorkBetweenDatabasesRow("Headquarters learns the daily sales", "—", "—", "—", "Event DailySalesClosed from another server")
    ];
}
