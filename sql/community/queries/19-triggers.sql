-- Triggers: changing a price leaves its trace in PriceHistory (Products_audit_price). Rolled back, so the sample stays as it is.
BEGIN;
UPDATE Products SET Price = 94.90 WHERE Sku = 'JG-COMP-750';
SELECT Product.Sku AS Sku, OldPrice, NewPrice, ChangedAt FROM PriceHistory ORDER BY Id DESC FETCH FIRST 1 ROW ONLY;
ROLLBACK;