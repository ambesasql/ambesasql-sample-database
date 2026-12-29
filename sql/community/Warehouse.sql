-- DrUalcman Enterprises: the tables of the warehouse (Warehouse), from AmbesaSQL® Community.
-- In Community they go into the one database, DrUalcman; in the paid editions, into Warehouse.
-- The warehouse knows the products by their Sku and the orders by their number, never by a relation to Store (MODEL.md, section 2).

CREATE TABLE Items (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Sku TEXT NOT NULL UNIQUE,
    Name TEXT NOT NULL,
    WeightGrams NUMBER:0 NOT NULL,
    CHECK (WeightGrams > 0)
);
COMMENT ON TABLE Items IS 'Every product variant the warehouse keeps, by its Sku';

CREATE TABLE Warehouses (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Code TEXT NOT NULL UNIQUE,
    Name TEXT NOT NULL,
    City TEXT NOT NULL,
    CountryCode TEXT NOT NULL,
    Location GEOGRAPHY:POINT NOT NULL,
    CHECK (LENGTH(CountryCode) = 2)
);
COMMENT ON TABLE Warehouses IS 'The warehouses of the company';

CREATE TABLE Stock (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    StockItem ITEM REFERENCES Items NOT NULL,
    Warehouse ITEM REFERENCES Warehouses NOT NULL,
    Quantity NUMBER:0 NOT NULL,
    MinimumQuantity NUMBER:0 NOT NULL,
    UNIQUE (StockItem, Warehouse),
    CHECK (Quantity >= 0),
    CHECK (MinimumQuantity >= 0)
);
COMMENT ON TABLE Stock IS 'How many units of each item each warehouse has, and below how many it orders more';

CREATE TABLE StockMovements (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Stock ITEM REFERENCES Stock NOT NULL,
    Quantity NUMBER:0 NOT NULL,
    Reason TEXT NOT NULL,
    Reference TEXT,
    MovedAt TIMESTAMP NOT NULL,
    CHECK (Reason IN ('purchase', 'return', 'adjustment', 'transfer')),
    CHECK (Quantity <> 0)
);
COMMENT ON TABLE StockMovements IS 'What came into or went out of the stock, except the sales, which are the lines of the orders';

CREATE TABLE Suppliers (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Name TEXT NOT NULL UNIQUE,
    CountryCode TEXT NOT NULL,
    Contact JSON,
    CHECK (LENGTH(CountryCode) = 2)
);
COMMENT ON TABLE Suppliers IS 'The makers the company buys from';

CREATE SEQUENCE PurchaseOrderNumbers START WITH 1;

CREATE TABLE PurchaseOrderLines (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    StockItem ITEM REFERENCES Items NOT NULL,
    Quantity NUMBER:0 NOT NULL,
    UnitCost NUMBER:2 NOT NULL,
    LineTotal NUMBER:2 GENERATED ALWAYS AS (ROUND(Quantity * UnitCost, 2)) STORED,
    CHECK (Quantity > 0)
);
COMMENT ON TABLE PurchaseOrderLines IS 'A line of a purchase order, owned by its order';

CREATE TABLE PurchaseOrders (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    PurchaseOrderNumber NUMBER:0 NOT NULL UNIQUE DEFAULT NEXT VALUE FOR PurchaseOrderNumbers,
    Supplier ITEM REFERENCES Suppliers NOT NULL,
    Warehouse ITEM REFERENCES Warehouses NOT NULL,
    Status TEXT NOT NULL DEFAULT 'ordered',
    OrderedAt TIMESTAMP NOT NULL,
    ExpectedOn DATE NOT NULL,
    ReceivedAt TIMESTAMP,
    Lines ARRAY REFERENCES PurchaseOrderLines ON DELETE CASCADE NOT NULL,
    Total NUMBER:2 GENERATED ALWAYS AS (SUM(Lines.LineTotal)) STORED,
    CHECK (COUNT(Lines.Id) >= 1),
    CHECK (Status IN ('ordered', 'received', 'cancelled'))
);
COMMENT ON TABLE PurchaseOrders IS 'What the warehouse orders from the suppliers, with its lines inside';

CREATE TABLE Shipments (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    OrderNumber NUMBER:0 NOT NULL INDEXED,
    Warehouse ITEM REFERENCES Warehouses NOT NULL,
    Carrier TEXT NOT NULL,
    TrackingNumber TEXT NOT NULL UNIQUE,
    ShippedAt TIMESTAMP NOT NULL,
    DeliveredAt TIMESTAMP,
    Destination GEOGRAPHY:POINT NOT NULL,
    CHECK (DeliveredAt IS NULL OR DeliveredAt >= ShippedAt),
    CHECK (Carrier IN ('Rapidex', 'EuroParcel', 'Mensajeros del Turia'))
);
COMMENT ON TABLE Shipments IS 'The parcels that leave a warehouse, each for an order of the shop, by its number';

-- One purchase order for each item of a warehouse below its minimum, to the supplier that sold it last and at its last cost, with enough to reach
-- twice the minimum.
CREATE PROCEDURE ReplenishStock(IN @WarehouseCode TEXT, OUT @PurchaseOrders NUMBER:0)
BEGIN ATOMIC
    DECLARE @WarehouseId NUMBER:0;
    DECLARE @SupplierId NUMBER:0;
    DECLARE @UnitCost NUMBER:2;
    DECLARE @Created NUMBER:0 DEFAULT 0;
    SET @WarehouseId = (SELECT Id FROM Warehouses WHERE Code = @WarehouseCode);
    IF @WarehouseId IS NULL THEN
        SIGNAL SQLSTATE '45020' SET MESSAGE_TEXT = 'There is no warehouse with that code';
    END IF;
    FOR low AS SELECT s.StockItem.Id AS ItemId, s.MinimumQuantity * 2 - s.Quantity AS Missing
               FROM Stock s WHERE s.Warehouse = @WarehouseId AND s.Quantity < s.MinimumQuantity DO
        SET @SupplierId = COALESCE(
            (SELECT po.Supplier.Id FROM PurchaseOrders po CROSS JOIN UNNEST(po.Lines) AS pl
             WHERE pl.StockItem = low.ItemId ORDER BY po.OrderedAt DESC FETCH FIRST 1 ROW ONLY),
            (SELECT MIN(Id) FROM Suppliers));
        SET @UnitCost = COALESCE(
            (SELECT pl.UnitCost FROM PurchaseOrders po CROSS JOIN UNNEST(po.Lines) AS pl
             WHERE pl.StockItem = low.ItemId ORDER BY po.OrderedAt DESC FETCH FIRST 1 ROW ONLY),
            1);
        INSERT INTO PurchaseOrders (Supplier, Warehouse, OrderedAt, ExpectedOn, Lines)
        VALUES (@SupplierId, @WarehouseId, CURRENT_TIMESTAMP, CURRENT_DATE + INTERVAL '7' DAY,
                JSON_ARRAY(JSON_OBJECT('StockItem': low.ItemId, 'Quantity': low.Missing, 'UnitCost': @UnitCost)));
        SET @Created = @Created + 1;
    END FOR;
    SET @PurchaseOrders = @Created;
END;
