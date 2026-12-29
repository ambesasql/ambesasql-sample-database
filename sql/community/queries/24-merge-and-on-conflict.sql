-- MERGE and ON CONFLICT: the goods received from a supplier update the stock of VLC; a setting is written whether it exists or not.
BEGIN;
MERGE INTO Stock s
USING (SELECT i.Id AS ItemId, w.Id AS WarehouseId, 20 AS Received
       FROM Items i CROSS JOIN Warehouses w
       WHERE w.Code = 'VLC' AND i.Sku LIKE 'JG-COMP-750-%') AS r
ON s.StockItem = r.ItemId AND s.Warehouse = r.WarehouseId
WHEN MATCHED THEN UPDATE SET Quantity = s.Quantity + r.Received
WHEN NOT MATCHED THEN INSERT (StockItem, Warehouse, Quantity, MinimumQuantity) VALUES (r.ItemId, r.WarehouseId, r.Received, 10);

INSERT INTO Settings (Name, Content) VALUES ('club_discount', {"percent": 12})
ON CONFLICT (Name) DO UPDATE SET Content = {"percent": 12}
RETURNING Name, Content;
ROLLBACK;