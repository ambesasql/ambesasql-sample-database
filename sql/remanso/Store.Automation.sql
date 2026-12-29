-- DrUalcman Enterprises, AmbesaSQL® Remanso: the work of Store that reaches Warehouse, after the history is loaded and Warehouse exists.
-- Community does it with triggers in its one database (sql/community/DrUalcman.Automation.sql); Remanso with jobs and database.table
-- queries; Marea with events (MODEL.md, section 5).

-- A trigger only reaches its own database, so the units of the sales are taken from the main warehouse, VLC, by a job. The
-- history is already in the stock of Warehouse: the job starts after the last order loaded.
INSERT INTO StockTakenUpTo (LastOrder, TakenAt) VALUES ((SELECT COALESCE(MAX(Id), 0) FROM Orders), CURRENT_TIMESTAMP);

CREATE JOB TakeStock
SCHEDULE EVERY INTERVAL '5' MINUTE STARTS TIMESTAMP '2024-01-01 00:00:00'
BEGIN
    DECLARE @From NUMBER:0;
    DECLARE @UpTo NUMBER:0;
    DECLARE @MainWarehouse NUMBER:0;
    SET @From = (SELECT LastOrder FROM StockTakenUpTo);
    SET @UpTo = (SELECT COALESCE(MAX(Id), @From) FROM Orders);
    SET @MainWarehouse = (SELECT Id FROM Warehouse.Warehouses WHERE Code = 'VLC');
    FOR line AS SELECT l.Variant.Sku AS Sku, SUM(l.Quantity) AS Quantity
                FROM Orders o CROSS JOIN UNNEST(o.Lines) AS l
                WHERE o.Id > @From AND o.Id <= @UpTo
                GROUP BY l.Variant.Sku DO
        UPDATE Warehouse.Stock
        SET Quantity = CASE WHEN Quantity > line.Quantity THEN Quantity - line.Quantity ELSE 0 END
        WHERE Warehouse = @MainWarehouse AND StockItem = (SELECT Id FROM Warehouse.Items WHERE Sku = line.Sku);
    END FOR;
    UPDATE StockTakenUpTo SET LastOrder = @UpTo, TakenAt = CURRENT_TIMESTAMP;
END;
COMMENT ON JOB TakeStock IS 'Every five minutes, the units of the new orders taken from the main warehouse of Warehouse (Community does it with a trigger)';

-- The closing of a month, from the sales of Store and the purchases and shipments of Warehouse
CREATE PROCEDURE CloseMonth(IN @Month DATE)
MODIFIES SQL DATA
BEGIN
    DECLARE @From TIMESTAMP;
    DECLARE @To TIMESTAMP;
    SET @From = CAST(@Month AS TIMESTAMP);
    SET @To = CAST(@Month + INTERVAL '1' MONTH AS TIMESTAMP);
    DELETE FROM MonthlyClosings WHERE ClosingMonth = @Month;
    INSERT INTO MonthlyClosings (ClosingMonth, OrderCount, SalesTotal, ReturnCount, PurchaseOrderCount, PurchasesTotal, ShipmentCount, ClosedAt)
    VALUES (@Month,
            (SELECT COUNT(*) FROM Orders WHERE PlacedAt >= @From AND PlacedAt < @To AND Status <> 'cancelled'),
            (SELECT COALESCE(SUM(Total), 0) FROM Orders WHERE PlacedAt >= @From AND PlacedAt < @To AND Status <> 'cancelled'),
            (SELECT COUNT(*) FROM OrderReturns WHERE RequestedAt >= @From AND RequestedAt < @To),
            (SELECT COUNT(*) FROM Warehouse.PurchaseOrders WHERE OrderedAt >= @From AND OrderedAt < @To),
            (SELECT COALESCE(SUM(Total), 0) FROM Warehouse.PurchaseOrders WHERE OrderedAt >= @From AND OrderedAt < @To),
            (SELECT COUNT(*) FROM Warehouse.Shipments WHERE ShippedAt >= @From AND ShippedAt < @To),
            CURRENT_TIMESTAMP);
END;

-- Every month of the history, closed one by one: a CALL lasts at most the TRANSACTION_TIMEOUT (5 minutes), even with COMMIT inside
CALL CloseMonth(DATE '2024-01-01');
CALL CloseMonth(DATE '2024-02-01');
CALL CloseMonth(DATE '2024-03-01');
CALL CloseMonth(DATE '2024-04-01');
CALL CloseMonth(DATE '2024-05-01');
CALL CloseMonth(DATE '2024-06-01');
CALL CloseMonth(DATE '2024-07-01');
CALL CloseMonth(DATE '2024-08-01');
CALL CloseMonth(DATE '2024-09-01');
CALL CloseMonth(DATE '2024-10-01');
CALL CloseMonth(DATE '2024-11-01');
CALL CloseMonth(DATE '2024-12-01');
CALL CloseMonth(DATE '2025-01-01');
CALL CloseMonth(DATE '2025-02-01');
CALL CloseMonth(DATE '2025-03-01');
CALL CloseMonth(DATE '2025-04-01');
CALL CloseMonth(DATE '2025-05-01');
CALL CloseMonth(DATE '2025-06-01');
CALL CloseMonth(DATE '2025-07-01');
CALL CloseMonth(DATE '2025-08-01');
CALL CloseMonth(DATE '2025-09-01');
CALL CloseMonth(DATE '2025-10-01');
CALL CloseMonth(DATE '2025-11-01');
CALL CloseMonth(DATE '2025-12-01');
CALL CloseMonth(DATE '2026-01-01');
CALL CloseMonth(DATE '2026-02-01');
CALL CloseMonth(DATE '2026-03-01');
CALL CloseMonth(DATE '2026-04-01');
CALL CloseMonth(DATE '2026-05-01');
CALL CloseMonth(DATE '2026-06-01');
CALL CloseMonth(DATE '2026-07-01');
CALL CloseMonth(DATE '2026-08-01');
CALL CloseMonth(DATE '2026-09-01');
CALL CloseMonth(DATE '2026-10-01');
CALL CloseMonth(DATE '2026-11-01');

-- The jobs of Store. The first run of each one is its next hour after the copy is restored.
CREATE JOB MonthlyClosing
SCHEDULE EVERY INTERVAL '1' MONTH STARTS TIMESTAMP '2024-02-01 01:00:00'
CALL CloseMonth(CAST(DATE_TRUNC('month', CURRENT_DATE - INTERVAL '1' MONTH) AS DATE));
COMMENT ON JOB MonthlyClosing IS 'On the first of each month, the closing of the month before';

CREATE JOB SyncItems
SCHEDULE EVERY INTERVAL '15' MINUTE STARTS TIMESTAMP '2024-01-01 00:00:00'
INSERT INTO Warehouse.Items (Sku, Name, WeightGrams)
SELECT v.Sku,
       COALESCE((SELECT p.Name || ' ' || v.SizeCode || ' ' || v.Color FROM Products p WHERE v.Id = ANY(p.Variants.Id)), v.Sku),
       COALESCE((SELECT CAST(p.Details.weightGrams AS NUMBER:0) FROM Products p WHERE v.Id = ANY(p.Variants.Id)), 500)
FROM ProductVariants v
WHERE NOT EXISTS (SELECT 1 FROM Warehouse.Items i WHERE i.Sku = v.Sku);
COMMENT ON JOB SyncItems IS 'Every quarter of an hour, each new variant of the catalogue becomes an item of Warehouse';

CREATE JOB SendSurveys
SCHEDULE EVERY INTERVAL '1' HOUR STARTS TIMESTAMP '2024-01-01 00:05:00'
INSERT INTO Surveys (SalesOrder, SentAt)
SELECT o.Id, CURRENT_TIMESTAMP
FROM Orders o JOIN Warehouse.Shipments s ON s.OrderNumber = o.OrderNumber
WHERE NOT EXISTS (SELECT 1 FROM Surveys v WHERE v.SalesOrder = o.Id);
COMMENT ON JOB SendSurveys IS 'Every hour, the survey of each order that Warehouse shipped';

CREATE JOB AnswerBackInStock
SCHEDULE EVERY INTERVAL '1' HOUR STARTS TIMESTAMP '2024-01-01 00:10:00'
UPDATE BackInStockAlerts a
JOIN ProductVariants v ON a.Variant = v.Id
SET a.NotifiedAt = CURRENT_TIMESTAMP
WHERE a.NotifiedAt IS NULL
  AND EXISTS (SELECT 1 FROM Warehouse.Items i JOIN Warehouse.Stock s ON s.StockItem.Id = i.Id WHERE i.Sku = v.Sku AND s.Quantity > 0);
COMMENT ON JOB AnswerBackInStock IS 'Every hour, the alerts of the variants that are in stock again in a warehouse';

CREATE JOB CleanOldSessions
SCHEDULE EVERY INTERVAL '1' DAY STARTS TIMESTAMP '2024-01-01 04:00:00'
BEGIN
    DELETE FROM WebSessions WHERE LastUsedAt < CURRENT_TIMESTAMP - INTERVAL '30' DAY;
    DELETE FROM Carts WHERE LastUsedAt < CURRENT_TIMESTAMP - INTERVAL '60' DAY;
    DELETE FROM TournamentReservations WHERE ReservedAt < CURRENT_TIMESTAMP - INTERVAL '7' DAY;
END;
COMMENT ON JOB CleanOldSessions IS 'Every night, the sessions, carts and reservations that are too old (Marea does it with TTL)';

-- The copies of Store: incremental every night, complete on Sundays and whenever there is no complete one yet in the folder.
-- The path is of the machine that runs the engine (on Linux, for example, /var/backups/DrUalcman); BACKUP creates the folder.
CREATE JOB NightlyBackup
SCHEDULE EVERY INTERVAL '1' DAY STARTS TIMESTAMP '2024-01-01 02:30:00'
NOT TRANSACTIONAL
BEGIN
    DECLARE EXIT HANDLER FOR SQLSTATE '58P01' BACKUP DATABASE Store TO 'C:\Backups\DrUalcman\Store.zip';
    BACKUP DATABASE Store TO 'C:\Backups\DrUalcman\Store.zip' INCREMENTAL;
END;
COMMENT ON JOB NightlyBackup IS 'Every night, an incremental copy of Store, or a complete one if there is none yet';

CREATE JOB SundayFullBackup
SCHEDULE EVERY INTERVAL '7' DAY STARTS TIMESTAMP '2024-01-07 02:00:00'
NOT TRANSACTIONAL
BACKUP DATABASE Store TO 'C:\Backups\DrUalcman\Store.zip';
COMMENT ON JOB SundayFullBackup IS 'Every Sunday, a complete copy of Store, from which the incremental ones of the week start';
