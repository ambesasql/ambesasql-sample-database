using DrUalcman.SampleDatabase.Generator.Schema;

namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>
/// The work of the warehouse: the stock of every item in each warehouse, its movements, the suppliers and their purchase orders, and the
/// shipments of the orders of the shop, which the warehouse knows by their number.
/// </summary>
public static class WarehouseOperationsGenerator
{
    private static readonly string[] SupplierNames =
        ["Tejidos Levante S.L.", "Tatamis del Mediterráneo S.A.", "Algodones de Ontinyent S.L.", "Bordados Turia S.L.", "Protecciones Deportivas Ibéricas S.L.",
         "Lisboa Sportswear Lda.", "Atelier Textile de Lyon SARL", "Officina Sportiva Torino S.r.l.", "Matten Werk Köln GmbH", "Electrónica de Marcadores S.L.",
         "Maderas del Maestrazgo S.L.", "Bolsas y Mochilas Elche S.L.", "Cinturones Castilla S.L.", "Nordic Mats Oy", "Porto Têxteis Lda.",
         "Confecciones Alcoi S.L.", "Sport Timing Solutions B.V.", "Gomas y Suelas Elda S.L.", "Polska Sport Textile Sp. z o.o.", "Hellas Martial Supplies",
         "Adriatic Textile d.o.o.", "Danube Sport Kft.", "Baltic Foam UAB", "Irish Dojo Supplies Ltd.", "Alpine Protection GmbH"];

    private static readonly string[] SupplierCountryCodes =
        ["es", "es", "es", "es", "es", "pt", "fr", "it", "de", "es", "es", "es", "es", "fi", "pt", "es", "nl", "es", "pl", "gr", "hr", "hu", "lt", "ie", "at"];

    private static readonly string[] MovementReasons = ["purchase", "return", "adjustment", "transfer"];
    private static readonly double[] MovementReasonWeights = [0.55, 0.2, 0.15, 0.1];

    public static void Generate(SampleGenerationContext context)
    {
        List<GeneratedStock> stock = GenerateStock(context);
        GenerateStockMovements(context, stock);
        List<int> supplierIds = GenerateSuppliers(context);
        GeneratePurchaseOrders(context, supplierIds);
        GenerateShipments(context);
    }

    private static List<GeneratedStock> GenerateStock(SampleGenerationContext context)
    {
        SampleRandom random = context.Random;
        GeneratedTable stockTable = context.DataSet.AddTable("Stock", SchemaPart.Warehouse, "Id", "StockItem", "Warehouse", "Quantity", "MinimumQuantity");
        List<GeneratedStock> stock = new List<GeneratedStock>();
        foreach (GeneratedVariant variant in context.Variants)
        {
            foreach (GeneratedWarehouse warehouse in context.Warehouses)
            {
                int stockId = stockTable.NextId;
                int minimumQuantity = warehouse.Code == "VLC" ? random.Between(10, 30) : random.Between(3, 10);
                int quantity = random.Chance(0.08) ? random.Between(0, minimumQuantity - 1)
                    : warehouse.Code == "VLC" ? random.Between(minimumQuantity, 250) : random.Between(minimumQuantity, 60);
                stockTable.AddRow(SqlLiteral.Integer(stockId), SqlLiteral.Integer(variant.ItemId), SqlLiteral.Integer(warehouse.Id),
                    SqlLiteral.Integer(quantity), SqlLiteral.Integer(minimumQuantity));
                stock.Add(new GeneratedStock(stockId, variant.ItemId, warehouse.Id));
            }
        }
        return stock;
    }

    private static void GenerateStockMovements(SampleGenerationContext context, List<GeneratedStock> stock)
    {
        SampleRandom random = context.Random;
        GeneratedTable movementsTable = context.DataSet.AddTable("StockMovements", SchemaPart.Warehouse, "Id", "Stock", "Quantity", "Reason", "Reference", "MovedAt");
        List<DateTimeOffset> movedAts = new List<DateTimeOffset>();
        for (int movementNumber = 0; movementNumber < context.Volumes.StockMovements; movementNumber++)
        {
            movedAts.Add(SampleCalendar.InstantIn("Europe/Madrid", random.DateBetween(SalesSeasons.FirstSalesDay, SampleCalendar.LastDay), random.TimeBetween(7, 18)));
        }
        movedAts.Sort();
        foreach (DateTimeOffset movedAt in movedAts)
        {
            string reason = MovementReasons[random.WeightedPosition(MovementReasonWeights)];
            int quantity = reason switch
            {
                "purchase" => random.Between(10, 200),
                "return" => random.Between(1, 3),
                "adjustment" => random.Chance(0.7) ? -random.Between(1, 5) : random.Between(1, 5),
                _ => random.Chance(0.5) ? -random.Between(5, 40) : random.Between(5, 40)
            };
            string? reference = reason switch
            {
                "purchase" => "PO-" + random.Between(1, Math.Max(1, context.Volumes.PurchaseOrders)),
                "return" => "ORDER-" + random.Pick(context.Orders).OrderNumber,
                "adjustment" => random.Pick(["yearly count", "damaged", "found in the count"]),
                _ => null
            };
            movementsTable.AddRow(SqlLiteral.Integer(movementsTable.NextId), SqlLiteral.Integer(random.Pick(stock).Id), SqlLiteral.Integer(quantity),
                SqlLiteral.Text(reason), SqlLiteral.OptionalText(reference), SqlLiteral.Timestamp(movedAt));
        }
    }

    private static List<int> GenerateSuppliers(SampleGenerationContext context)
    {
        SampleRandom random = context.Random;
        GeneratedTable suppliersTable = context.DataSet.AddTable("Suppliers", SchemaPart.Warehouse, "Id", "Name", "CountryCode", "Contact");
        List<int> supplierIds = new List<int>();
        for (int supplierPosition = 0; supplierPosition < Math.Min(context.Volumes.Suppliers, SupplierNames.Length); supplierPosition++)
        {
            int supplierId = suppliersTable.NextId;
            string contact = "{\"email\": \"orders" + supplierId + "@example.org\", \"phone\": \"+34 9" + random.Digits(8) + "\", \"paymentDays\": " +
                random.Pick([30, 60, 90]) + "}";
            suppliersTable.AddRow(SqlLiteral.Integer(supplierId), SqlLiteral.Text(SupplierNames[supplierPosition]),
                SqlLiteral.Text(SupplierCountryCodes[supplierPosition]), SqlLiteral.Json(contact));
            supplierIds.Add(supplierId);
        }
        return supplierIds;
    }

    private static void GeneratePurchaseOrders(SampleGenerationContext context, List<int> supplierIds)
    {
        SampleRandom random = context.Random;
        GeneratedTable linesTable = context.DataSet.AddTable("PurchaseOrderLines", SchemaPart.Warehouse, "Id", "StockItem", "Quantity", "UnitCost");
        GeneratedTable ordersTable = context.DataSet.AddTable("PurchaseOrders", SchemaPart.Warehouse,
            "Id", "Supplier", "Warehouse", "Status", "OrderedAt", "ExpectedOn", "ReceivedAt", "Lines");
        List<DateTimeOffset> orderedAts = new List<DateTimeOffset>();
        for (int orderNumber = 0; orderNumber < context.Volumes.PurchaseOrders; orderNumber++)
        {
            orderedAts.Add(SampleCalendar.InstantIn("Europe/Madrid", random.DateBetween(new DateOnly(2023, 11, 1), SampleCalendar.LastDay), random.TimeBetween(8, 14)));
        }
        orderedAts.Sort();
        foreach (DateTimeOffset orderedAt in orderedAts)
        {
            List<int> lineIds = new List<int>();
            foreach (GeneratedVariant variant in random.SeveralOf(context.Variants, Math.Min(context.Variants.Count, random.Between(5, 15))))
            {
                int lineId = linesTable.NextId;
                decimal unitCost = Math.Round(variant.Product.Price * random.DecimalBetween(0.35m, 0.5m, 2), 2);
                linesTable.AddRow(SqlLiteral.Integer(lineId), SqlLiteral.Integer(variant.ItemId), SqlLiteral.Integer(random.Between(10, 200)),
                    SqlLiteral.Number(unitCost));
                lineIds.Add(lineId);
            }
            DateOnly expectedOn = DateOnly.FromDateTime(orderedAt.Date).AddDays(random.Between(7, 30));
            DateTimeOffset receivedAt = SampleCalendar.InstantIn("Europe/Madrid", expectedOn.AddDays(random.Between(-2, 5)), random.TimeBetween(8, 14));
            string status = random.Chance(0.03) ? "cancelled" : receivedAt <= AfterSalesGenerator.LastInstant ? "received" : "ordered";
            ordersTable.AddRow(
                SqlLiteral.Integer(ordersTable.NextId),
                SqlLiteral.Integer(random.Pick(supplierIds)),
                SqlLiteral.Integer(random.Chance(0.7) ? context.Warehouses[0].Id : random.Pick(context.Warehouses).Id),
                SqlLiteral.Text(status),
                SqlLiteral.Timestamp(orderedAt),
                SqlLiteral.Date(expectedOn),
                SqlLiteral.OptionalTimestamp(status == "received" ? receivedAt : null),
                SqlLiteral.KeyList(lineIds));
        }
    }

    private static void GenerateShipments(SampleGenerationContext context)
    {
        SampleRandom random = context.Random;
        GeneratedTable shipmentsTable = context.DataSet.AddTable("Shipments", SchemaPart.Warehouse,
            "Id", "OrderNumber", "Warehouse", "Carrier", "TrackingNumber", "ShippedAt", "DeliveredAt", "Destination");
        foreach (GeneratedOrder order in context.Orders.Where(order => order.IsShipped))
        {
            bool inSpain = order.DeliveryZone!.CountryCode == "ES";
            string carrier = inSpain ? random.Pick(["Rapidex", "Rapidex", "Mensajeros del Turia", "EuroParcel"]) : random.Pick(["EuroParcel", "EuroParcel", "Rapidex"]);
            string trackingPrefix = carrier switch { "Rapidex" => "RPX", "EuroParcel" => "EUP", _ => "MDT" };
            GeneratedWarehouse warehouse = random.Chance(0.8) ? context.Warehouses[0] : random.Pick(context.Warehouses);
            shipmentsTable.AddRow(
                SqlLiteral.Integer(shipmentsTable.NextId),
                SqlLiteral.Integer(order.OrderNumber),
                SqlLiteral.Integer(warehouse.Id),
                SqlLiteral.Text(carrier),
                SqlLiteral.Text(trackingPrefix + order.OrderNumber.ToString("D9") + random.Digits(2)),
                SqlLiteral.Timestamp(order.ShippedAt),
                SqlLiteral.OptionalTimestamp(order.DeliveredAt),
                SqlLiteral.Point(order.Customer.Address.Longitude, order.Customer.Address.Latitude));
        }
    }
}
