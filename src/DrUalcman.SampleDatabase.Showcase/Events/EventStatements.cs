using System.Globalization;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Events;

public static class EventStatements
{
    public const int LOG_ENTRIES_OF_EACH_DATABASE = 50;
    public const string SHIPPING_CARRIER = "Rapidex";
    public const string TRACKING_NUMBER_PREFIX = "RPX-SHOWCASE-";
    private const string DESTINATION_OF_THE_PARCEL = "ST_Point(-0.3763, 39.4699)";

    public static ShownStatement Events(IReadOnlyList<string> databaseNames)
    {
        ShownStatement statement = new ShownStatement("The events that each database of the copy sends",
            "SELECT EVENT_CATALOG, EVENT_NAME, PARAMETERS, STATUS FROM INFORMATION_SCHEMA.EVENTS" + Environment.NewLine +
            $"WHERE EVENT_CATALOG IN ({DatabaseList(databaseNames)})" + Environment.NewLine + "ORDER BY EVENT_CATALOG, EVENT_NAME;");
        return statement;
    }

    public static ShownStatement Links(IReadOnlyList<string> databaseNames)
    {
        ShownStatement statement = new ShownStatement("The links: which database receives each event, their state and what waits for their logic",
            "SELECT LINK_CATALOG, LINK_NAME, SOURCE_DATABASE, SOURCE_EVENT, STATUS, RECEIVED FROM INFORMATION_SCHEMA.EVENT_LINKS" + Environment.NewLine +
            $"WHERE LINK_CATALOG IN ({DatabaseList(databaseNames)})" + Environment.NewLine + "ORDER BY LINK_CATALOG, LINK_NAME;");
        return statement;
    }

    public static ShownStatement LogOf(string databaseName)
    {
        ShownStatement statement = new ShownStatement($"What {databaseName} wrote in its log of events: its last {LOG_ENTRIES_OF_EACH_DATABASE} entries",
            ActivityStatements.InDatabase(databaseName,
                "SELECT LOGGED_AT, ACTION, EVENT_NAME, SOURCE_DATABASE, LINK_NAME, TARGET_DATABASE, HOPS, ATTEMPTS, ERROR" + Environment.NewLine +
                "FROM INFORMATION_SCHEMA.EVENT_LOG" + Environment.NewLine +
                $"ORDER BY LOGGED_AT DESC FETCH FIRST {LOG_ENTRIES_OF_EACH_DATABASE} ROWS ONLY;"));
        return statement;
    }

    public static ShownStatement ReservationsOf(string warehouseDatabase, long orderNumber)
    {
        ShownStatement statement = new ShownStatement($"The reservation of the order {orderNumber} in {warehouseDatabase}, written by the link ReserveStock",
            ActivityStatements.InDatabase(warehouseDatabase,
                "SELECT Id, OrderNumber, StockItem.Sku AS Sku, Quantity, ReservedAt, Released FROM StockReservations" + Environment.NewLine +
                $"WHERE OrderNumber = {Number(orderNumber)};"));
        return statement;
    }

    public static ShownStatement Ship(string warehouseDatabase, long orderNumber)
    {
        ShownStatement statement = new ShownStatement(
            $"Ship the order {orderNumber}: the parcel leaves {ActivityStatements.MAIN_WAREHOUSE_CODE}, and the trigger Shipments_send_shipped sends " +
            "OrderShipped",
            ActivityStatements.InDatabase(warehouseDatabase,
                "INSERT INTO Shipments (OrderNumber, Warehouse, Carrier, TrackingNumber, ShippedAt, Destination)" + Environment.NewLine +
                $"VALUES ({Number(orderNumber)}, (SELECT Id FROM Warehouses WHERE Code = {SqlTextLiteral.Quote(ActivityStatements.MAIN_WAREHOUSE_CODE)}), " +
                $"{SqlTextLiteral.Quote(SHIPPING_CARRIER)}, {SqlTextLiteral.Quote(TRACKING_NUMBER_PREFIX + Number(orderNumber))}, CURRENT_TIMESTAMP, " +
                DESTINATION_OF_THE_PARCEL + ")" + Environment.NewLine +
                "RETURNING Id, OrderNumber, TrackingNumber, ShippedAt;"));
        return statement;
    }

    public static ShownStatement OrderAndItsSurvey(string storeDatabase, long orderNumber)
    {
        ShownStatement statement = new ShownStatement($"The order {orderNumber} in {storeDatabase}, with the survey that the link MarkShipped opens",
            ActivityStatements.InDatabase(storeDatabase,
                "SELECT o.OrderNumber, o.Status, s.SentAt AS SurveySentAt FROM Orders o" + Environment.NewLine +
                "LEFT JOIN Surveys s ON s.SalesOrder = o.Id" + Environment.NewLine +
                $"WHERE o.OrderNumber = {Number(orderNumber)};"));
        return statement;
    }

    private static string DatabaseList(IReadOnlyList<string> databaseNames)
    {
        string databaseList = string.Join(", ", databaseNames.Select(SqlTextLiteral.Quote));
        return databaseList;
    }

    private static string Number(long number)
    {
        string numberText = number.ToString(CultureInfo.InvariantCulture);
        return numberText;
    }
}
