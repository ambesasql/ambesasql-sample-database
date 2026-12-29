-- Native types: NUMBER:d, TEXT, BOOLEAN and GUID.
-- The biggest orders, with their public id (a GUID) and their total (NUMBER:2, in euros).
SELECT OrderNumber, PublicId, Channel, Total
FROM Orders
WHERE Total > 300
ORDER BY Total DESC
FETCH FIRST 10 ROWS ONLY;