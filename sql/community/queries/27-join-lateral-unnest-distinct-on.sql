-- JOIN, LATERAL, UNNEST and DISTINCT ON.
-- The last order of each customer:
SELECT DISTINCT ON (Customer.Id) Customer.Id AS Customer, OrderNumber, PlacedAt
FROM Orders
ORDER BY Customer.Id, PlacedAt DESC
FETCH FIRST 10 ROWS ONLY;

-- Each line of an order, one row per line:
SELECT o.OrderNumber, l.Variant.Sku AS Sku, l.Quantity, l.LineTotal
FROM Orders o
CROSS JOIN UNNEST(o.Lines) AS l
WHERE o.OrderNumber = 1043;

-- The two biggest orders of each club:
SELECT k.Name AS Club, b.OrderNumber, b.Total
FROM Clubs k
CROSS JOIN LATERAL (SELECT OrderNumber, Total FROM Orders o WHERE o.Club = k.Id ORDER BY Total DESC FETCH FIRST 2 ROWS ONLY) AS b
ORDER BY k.Name, b.Total DESC;