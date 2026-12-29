-- RETURNING: what an INSERT, UPDATE or DELETE wrote, in the same statement. Rolled back.
BEGIN;
UPDATE Products SET Price = ROUND(Price * 1.05, 2) WHERE Sku LIKE 'BT-%' RETURNING Sku, Name, Price;
ROLLBACK;