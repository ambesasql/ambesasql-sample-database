-- DrUalcman Enterprises, AmbesaSQL® Remanso: the jobs of Warehouse, after the history is loaded.

CREATE JOB MorningReplenishment
SCHEDULE EVERY INTERVAL '1' DAY STARTS TIMESTAMP '2024-01-01 07:00:00'
BEGIN
    DECLARE @PurchaseOrders NUMBER:0;
    CALL ReplenishStock('VLC', @PurchaseOrders);
    CALL ReplenishStock('MAD', @PurchaseOrders);
    CALL ReplenishStock('ZAZ', @PurchaseOrders);
END;
COMMENT ON JOB MorningReplenishment IS 'Every morning, a purchase order to a supplier for what went below its minimum in each warehouse';

-- The copies of Warehouse, as those of Store: incremental every night, complete on Sundays and whenever there is none yet.
CREATE JOB NightlyBackup
SCHEDULE EVERY INTERVAL '1' DAY STARTS TIMESTAMP '2024-01-01 02:45:00'
NOT TRANSACTIONAL
BEGIN
    DECLARE EXIT HANDLER FOR SQLSTATE '58P01' BACKUP DATABASE Warehouse TO 'C:\Backups\DrUalcman\Warehouse.zip';
    BACKUP DATABASE Warehouse TO 'C:\Backups\DrUalcman\Warehouse.zip' INCREMENTAL;
END;
COMMENT ON JOB NightlyBackup IS 'Every night, an incremental copy of Warehouse, or a complete one if there is none yet';

CREATE JOB SundayFullBackup
SCHEDULE EVERY INTERVAL '7' DAY STARTS TIMESTAMP '2024-01-07 02:15:00'
NOT TRANSACTIONAL
BACKUP DATABASE Warehouse TO 'C:\Backups\DrUalcman\Warehouse.zip';
COMMENT ON JOB SundayFullBackup IS 'Every Sunday, a complete copy of Warehouse, from which the incremental ones of the week start';
