-- DrUalcman Enterprises, AmbesaSQL® Marea: what Warehouse adds to the tables of Community (sql/community/Warehouse.sql), which it runs first.
-- The two tables that the links of the events of Store write, and the events that Warehouse sends to Store.

CREATE TABLE StockReservations (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    OrderNumber NUMBER:0 NOT NULL INDEXED,
    StockItem ITEM REFERENCES Items NOT NULL,
    Quantity NUMBER:0 NOT NULL,
    ReservedAt TIMESTAMP NOT NULL,
    Released BOOLEAN NOT NULL DEFAULT FALSE,
    CHECK (Quantity > 0)
);
COMMENT ON TABLE StockReservations IS 'The units taken from the stock for an order of Store, written by the link of the event OrderPlaced and released when it is shipped';

CREATE TABLE ReturnReceipts (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    OrderNumber NUMBER:0 NOT NULL INDEXED,
    StockItem ITEM REFERENCES Items NOT NULL,
    Quantity NUMBER:0 NOT NULL,
    ExpectedAt TIMESTAMP NOT NULL,
    ReceivedAt TIMESTAMP,
    CHECK (Quantity > 0)
);
COMMENT ON TABLE ReturnReceipts IS 'The lines that customers send back, expected by the link of the event ReturnRequested';

-- A parcel that left, for Store to mark its order as shipped and open its survey
CREATE EVENT OrderShipped (@id NUMBER:0) AS
SELECT s.OrderNumber, s.Carrier, s.TrackingNumber, s.ShippedAt
FROM Shipments s
WHERE s.Id = @id;

-- An item that has units again in a warehouse, for Store to answer the alerts of whoever asked for it
CREATE EVENT StockReceived (@id NUMBER:0) AS
SELECT s.StockItem.Sku AS Sku, s.Warehouse.Code AS WarehouseCode, s.Quantity
FROM Stock s
WHERE s.Id = @id;
