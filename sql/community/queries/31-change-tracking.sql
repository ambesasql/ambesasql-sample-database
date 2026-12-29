-- Change tracking: what changed in the catalogue since a version. The copy starts with nothing changed, with tracking on Products and Stock.
-- A change of price, inside a transaction that is rolled back, and what CHANGETABLE says of it:
BEGIN;
SELECT CHANGE_TRACKING_CURRENT_VERSION() AS VersionBefore;
UPDATE Products SET Price = 94.90 WHERE Sku = 'JG-COMP-750';
SELECT p.Sku, p.Price, c.SYS_CHANGE_OPERATION AS Operation
FROM CHANGETABLE(CHANGES Products, 0) AS c
JOIN Products p ON p.Id = c.Id;
ROLLBACK;