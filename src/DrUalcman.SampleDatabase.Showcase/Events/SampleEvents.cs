using DrUalcman.SampleDatabase.Showcase.Copies;

namespace DrUalcman.SampleDatabase.Showcase.Events;

public static class SampleEvents
{
    public const string ORDER_PLACED = "OrderPlaced";
    public const string ORDER_SHIPPED = "OrderShipped";

    public static IReadOnlyList<SampleEvent> All { get; } =
    [
        new SampleEvent(ORDER_PLACED, SampleDatabaseNames.STORE, "ReserveStock", SampleDatabaseNames.WAREHOUSE,
            "Reserves the units of each line in StockReservations and takes them from the stock of VLC",
            "Remanso: the job TakeStock, every five minutes"),
        new SampleEvent("ReturnRequested", SampleDatabaseNames.STORE, "ExpectReturn", SampleDatabaseNames.WAREHOUSE,
            "Expects the line sent back in ReturnReceipts, a week later",
            "Remanso: nothing; Warehouse did not expect the returns"),
        new SampleEvent("VariantAdded", SampleDatabaseNames.STORE, "AddItem", SampleDatabaseNames.WAREHOUSE,
            "Keeps the new variant as an item of Items",
            "Remanso: the job SyncItems, with database.table"),
        new SampleEvent(ORDER_SHIPPED, SampleDatabaseNames.WAREHOUSE, "MarkShipped", SampleDatabaseNames.STORE,
            "Marks the order as shipped and opens its survey",
            "Remanso: the job SendSurveys, reading Warehouse.Shipments"),
        new SampleEvent("StockReceived", SampleDatabaseNames.WAREHOUSE, "AnswerBackInStock", SampleDatabaseNames.STORE,
            "Answers the alerts of the variant and sends NOTIFY back_in_stock",
            "Remanso: the job AnswerBackInStock")
    ];

    public static IReadOnlyList<SampleEvent> SentFrom(string databaseName)
    {
        List<SampleEvent> events = All.Where(sampleEvent => string.Equals(sampleEvent.SentFrom, databaseName, StringComparison.OrdinalIgnoreCase)).ToList();
        return events;
    }

    public static SampleEvent? Named(string eventName)
    {
        SampleEvent? sampleEvent = All.FirstOrDefault(candidate => string.Equals(candidate.Name, eventName, StringComparison.OrdinalIgnoreCase));
        return sampleEvent;
    }
}
