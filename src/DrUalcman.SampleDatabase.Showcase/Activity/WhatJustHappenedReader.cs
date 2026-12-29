using System.Globalization;
using System.Text.Json;
using AmbesaSql.Entities.Interfaces.SQL;
using DrUalcman.SampleDatabase.Showcase.Events;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Activity;

public static class WhatJustHappenedReader
{
    public static async Task<WhatJustHappened> ReadAsync(IAmbesaSqlDatabases engineDatabases, ActivityDatabases databases, ReceivedNotification notification)
    {
        WhatJustHappened whatJustHappened = notification.IsEvent
            ? EventDataOf(notification)
            : notification.Channel.ToLowerInvariant() switch
            {
                ActivityChannels.ORDER_PLACED => await ReadOrderAsync(engineDatabases, databases, notification),
                ActivityChannels.REVIEW_FLAGGED => await ReadReviewAsync(engineDatabases, notification),
                ActivityChannels.LOW_STOCK => await ReadLowStockAsync(engineDatabases, notification),
                _ => new WhatJustHappened(notification.Channel, "This program does not read anything for this channel.", [])
            };
        return whatJustHappened;
    }

    private static WhatJustHappened EventDataOf(ReceivedNotification notification)
    {
        SampleEvent? sampleEvent = SampleEvents.Named(notification.Channel);
        string whoReceivesIt = sampleEvent is null
            ? "No link of this copy receives it."
            : $"The link {sampleEvent.LinkName} of {sampleEvent.ReceivedIn} received the same rows: {sampleEvent.WhatTheLinkDoes.ToLowerInvariant()}.";
        string eventData = notification.Payload;
        try
        {
            eventData = JsonRows.Indented(notification.Payload);
        }
        catch (JsonException)
        {
            // The data of an event is a JSON array; anything else is shown as it came.
        }
        WhatJustHappened whatJustHappened = new WhatJustHappened($"The event {notification.Channel} of {notification.Database}",
            "The data of the event, as LISTEN EVENT received it on this session when its transaction committed: the rows of its query, without a " +
            "read. " + whoReceivesIt + " The page Events follows an order there and back.", [], eventData);
        return whatJustHappened;
    }

    private static async Task<WhatJustHappened> ReadOrderAsync(IAmbesaSqlDatabases engineDatabases, ActivityDatabases databases, ReceivedNotification notification)
    {
        List<ReadAndItsRows> reads = [];
        WhatJustHappened whatJustHappened;
        if (long.TryParse(notification.Payload, NumberStyles.Integer, CultureInfo.InvariantCulture, out long orderNumber))
        {
            StatementOutcome orderOutcome = await StatementRunner.RunShownAsync(engineDatabases, ActivityStatements.OrderByNumber(notification.Database, orderNumber));
            reads.Add(new ReadAndItsRows(orderOutcome));
            if (databases.WarehouseDatabase is string warehouseDatabase)
            {
                foreach (string sku in SkusOfTheLines(orderOutcome.RowsJson))
                {
                    reads.Add(new ReadAndItsRows(await StatementRunner.RunShownAsync(engineDatabases,
                        ActivityStatements.StockOfSkuIn(warehouseDatabase, sku, ActivityStatements.MAIN_WAREHOUSE_CODE))));
                }
            }
            whatJustHappened = new WhatJustHappened($"The order {orderNumber}",
                "The trigger Orders_placed sent order_placed with the number of the order. The engine numbered it with the sequence OrderNumbers " +
                "and calculated the total of each line and of the order (generated columns). " + StockMovementExplanation.For(databases.Edition), reads);
        }
        else
        {
            whatJustHappened = new WhatJustHappened(ActivityChannels.ORDER_PLACED, $"The text of the notification, «{notification.Payload}», is not an order number.", reads);
        }
        return whatJustHappened;
    }

    private static async Task<WhatJustHappened> ReadReviewAsync(IAmbesaSqlDatabases engineDatabases, ReceivedNotification notification)
    {
        List<ReadAndItsRows> reads = [];
        WhatJustHappened whatJustHappened;
        if (long.TryParse(notification.Payload, NumberStyles.Integer, CultureInfo.InvariantCulture, out long reviewKey))
        {
            reads.Add(new ReadAndItsRows(await StatementRunner.RunShownAsync(engineDatabases, ActivityStatements.ReviewByKey(notification.Database, reviewKey))));
            whatJustHappened = new WhatJustHappened($"The review {reviewKey}",
                "The trigger Reviews_flagged sent review_flagged with the key of the review when Flagged became TRUE. ProductRatings, a materialized " +
                "view REFRESH IMMEDIATE, is already up to date.", reads);
        }
        else
        {
            whatJustHappened = new WhatJustHappened(ActivityChannels.REVIEW_FLAGGED, $"The text of the notification, «{notification.Payload}», is not a key.", reads);
        }
        return whatJustHappened;
    }

    private static async Task<WhatJustHappened> ReadLowStockAsync(IAmbesaSqlDatabases engineDatabases, ReceivedNotification notification)
    {
        List<ReadAndItsRows> reads = [];
        int separatorPosition = notification.Payload.LastIndexOf(ActivityChannels.LOW_STOCK_WAREHOUSE_SEPARATOR, StringComparison.Ordinal);
        WhatJustHappened whatJustHappened;
        if (separatorPosition > 0)
        {
            string sku = notification.Payload[..separatorPosition];
            string warehouseCode = notification.Payload[(separatorPosition + ActivityChannels.LOW_STOCK_WAREHOUSE_SEPARATOR.Length)..];
            reads.Add(new ReadAndItsRows(await StatementRunner.RunShownAsync(engineDatabases,
                ActivityStatements.StockOfSkuIn(notification.Database, sku, warehouseCode))));
            whatJustHappened = new WhatJustHappened($"{sku} in {warehouseCode}",
                "The trigger Stock_low sent low_stock when the quantity fell below its minimum; the procedure ReplenishStock is the one " +
                "that orders more of what is below it.", reads);
        }
        else
        {
            whatJustHappened = new WhatJustHappened(ActivityChannels.LOW_STOCK, $"The text of the notification, «{notification.Payload}», is not «Sku in warehouse».", reads);
        }
        return whatJustHappened;
    }

    private static IReadOnlyList<string> SkusOfTheLines(string? orderRowsJson)
    {
        List<string> skus = [];
        IReadOnlyList<JsonElement> orders = JsonRows.Of(orderRowsJson);
        if (orders.Count == 1 && JsonRows.PropertyOf(orders[0], "Lines") is JsonElement lines && lines.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement line in lines.EnumerateArray())
            {
                string? sku = JsonRows.PropertyOf(line, "Variant") is JsonElement variant ? JsonRows.TextOf(variant, "Sku") : null;
                if (sku is not null && !skus.Contains(sku))
                {
                    skus.Add(sku);
                }
            }
        }
        return skus;
    }
}
