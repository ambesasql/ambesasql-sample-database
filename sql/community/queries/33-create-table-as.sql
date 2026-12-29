-- CREATE TABLE ... AS: a copy of the orders of 2024, with its data, and gone again.
CREATE TABLE Orders2024 AS SELECT OrderNumber, PlacedAt, Channel, Total FROM Orders WHERE PlacedAt < '2025-01-01 00:00:00' WITH DATA;
SELECT COUNT(*) AS Orders, SUM(Total) AS Sales FROM Orders2024;
DROP TABLE Orders2024;