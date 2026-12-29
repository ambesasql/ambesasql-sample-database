-- Temporary tables: a price list imported into a table that only this session sees, and merged into the catalogue. Rolled back.
-- ON COMMIT PRESERVE ROWS keeps the rows after each statement; without it, as in the SQL standard, they are deleted at each commit.
CREATE TEMPORARY TABLE PriceList (Sku TEXT PRIMARY KEY, NewPrice NUMBER:2) ON COMMIT PRESERVE ROWS;
INSERT INTO PriceList (Sku, NewPrice) VALUES ('jg-comp-750', 219.90);
BEGIN;
UPDATE Products p JOIN PriceList l ON LOWER(p.Sku) = l.Sku SET p.Price = l.NewPrice RETURNING p.Sku, p.Price;
ROLLBACK;
DROP TABLE PriceList;