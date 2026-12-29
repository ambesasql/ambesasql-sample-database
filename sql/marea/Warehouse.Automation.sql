-- DrUalcman Enterprises, AmbesaSQL® Marea: what Warehouse does with the events of Store, and what it sends back, after the history is loaded.
-- It runs after sql/remanso/Warehouse.Automation.sql, whose jobs (the morning replenishment and the copies) stay.

-- A new order reserves its units in the main warehouse, VLC: without enough stock, the logic fails and EVENT_LOG says FAILED
CREATE EVENT LINK ReserveStock
FROM DATABASE Store EVENT OrderPlaced
AS BEGIN
    DECLARE @MainWarehouse NUMBER:0;
    SET @MainWarehouse = (SELECT Id FROM Warehouses WHERE Code = 'VLC');
    FOR line AS SELECT j.OrderNumber, i.Id AS ItemId, j.Quantity
                FROM JSON_TABLE(@data, '$[*]' COLUMNS (
                    OrderNumber NUMBER:0 PATH '$.orderNumber',
                    Sku TEXT PATH '$.sku',
                    Quantity NUMBER:0 PATH '$.quantity')) AS j
                JOIN Items i ON i.Sku = j.Sku DO
        INSERT INTO StockReservations (OrderNumber, StockItem, Quantity, ReservedAt)
        VALUES (line.OrderNumber, line.ItemId, line.Quantity, CURRENT_TIMESTAMP);
        UPDATE Stock SET Quantity = Quantity - line.Quantity WHERE Warehouse = @MainWarehouse AND StockItem = line.ItemId;
    END FOR;
END;

-- A return is expected a week after it is requested
CREATE EVENT LINK ExpectReturn
FROM DATABASE Store EVENT ReturnRequested
AS INSERT INTO ReturnReceipts (OrderNumber, StockItem, Quantity, ExpectedAt)
   SELECT j.OrderNumber, i.Id, j.Quantity, CURRENT_TIMESTAMP + INTERVAL '7' DAY
   FROM JSON_TABLE(@data, '$[*]' COLUMNS (
       OrderNumber NUMBER:0 PATH '$.orderNumber',
       Sku TEXT PATH '$.sku',
       Quantity NUMBER:0 PATH '$.quantity')) AS j
   JOIN Items i ON i.Sku = j.Sku;

-- A new variant of the catalogue becomes an item
CREATE EVENT LINK AddItem
FROM DATABASE Store EVENT VariantAdded
AS INSERT INTO Items (Sku, Name, WeightGrams)
   SELECT j.Sku, j.Name, j.WeightGrams
   FROM JSON_TABLE(@data, '$[*]' COLUMNS (
       Sku TEXT PATH '$.sku',
       Name TEXT PATH '$.name',
       WeightGrams NUMBER:0 PATH '$.weightGrams')) AS j
   WHERE NOT EXISTS (SELECT 1 FROM Items i WHERE i.Sku = j.Sku);

-- A parcel that leaves tells Store, and its reservations are released
CREATE TRIGGER Shipments_send_shipped
    AFTER INSERT ON Shipments
    FOR EACH ROW
    SEND EVENT OrderShipped (NEW.Id);

CREATE TRIGGER Shipments_release_reservations
    AFTER INSERT ON Shipments
    FOR EACH ROW
    UPDATE StockReservations SET Released = TRUE WHERE OrderNumber = NEW.OrderNumber AND NOT Released;

-- An item with units again tells Store. NOT FOR EVENTS: only what the staff brings in (a purchase order received, a return put back) answers
-- the alerts; a write of Stock made by the logic of an event, such as the reservations of OrderPlaced, never sends an event back to Store, so an
-- event never answers another one in a loop.
CREATE TRIGGER Stock_send_received
    AFTER UPDATE OF Quantity ON Stock
    NOT FOR EVENTS
    FOR EACH ROW
    WHEN (OLD.Quantity = 0 AND NEW.Quantity > 0)
    SEND EVENT StockReceived (NEW.Id);
