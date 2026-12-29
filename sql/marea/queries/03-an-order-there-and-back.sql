-- An order goes to Warehouse and comes back: committed, not rolled back, because an event leaves only when its transaction commits.
-- Store places the order; OrderPlaced reaches Warehouse, whose link ReserveStock reserves its units.
USE Store;
INSERT INTO Orders {"Customer": 5, "Channel": "online", "PlacedAt": "2026-11-30 12:00:00+01:00", "Lines": [{"Variant": 12, "Quantity": 1, "UnitPrice": 89.90}]}
RETURNING OrderNumber;
-- A second later, in Warehouse (the order number is the one RETURNING gave):
USE Warehouse;
SELECT OrderNumber, StockItem.Sku AS Sku, Quantity, ReservedAt, Released
FROM StockReservations
ORDER BY Id DESC
FETCH FIRST 5 ROWS ONLY;
-- Warehouse ships it; OrderShipped reaches Store, whose link MarkShipped changes its status and opens its survey.
INSERT INTO Shipments (OrderNumber, Warehouse, Carrier, TrackingNumber, ShippedAt, Destination)
VALUES ((SELECT MAX(OrderNumber) FROM Store.Orders), 1, 'Rapidex', 'RPX-EXAMPLE-0001', CURRENT_TIMESTAMP, ST_Point(-0.3763, 39.4699));
-- A second later, in Store:
USE Store;
SELECT o.OrderNumber, o.Status, s.SentAt AS SurveySentAt
FROM Orders o LEFT JOIN Surveys s ON s.SalesOrder = o.Id
ORDER BY o.Id DESC
FETCH FIRST 1 ROW ONLY;
