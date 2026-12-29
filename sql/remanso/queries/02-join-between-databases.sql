-- A JOIN between two databases: each order of Store with the parcel that Warehouse sent for it, by its number.
USE Store;
SELECT o.OrderNumber, o.PlacedAt, s.Carrier, s.TrackingNumber, s.ShippedAt, s.DeliveredAt
FROM Orders o
JOIN Warehouse.Shipments s ON s.OrderNumber = o.OrderNumber
WHERE o.OrderNumber = 1043;