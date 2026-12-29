-- Several databases and database.table: from Store, what is below its minimum in the warehouses of Warehouse.
USE Store;
SELECT w.Code AS WarehouseCode, i.Sku, i.Name, s.Quantity, s.MinimumQuantity
FROM Warehouse.Stock s
JOIN Warehouse.Items i ON s.StockItem = i.Id
JOIN Warehouse.Warehouses w ON s.Warehouse = w.Id
WHERE s.Quantity < s.MinimumQuantity
ORDER BY w.Code, i.Sku
FETCH FIRST 20 ROWS ONLY;