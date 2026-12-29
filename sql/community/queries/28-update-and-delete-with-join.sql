-- UPDATE and DELETE with JOIN: a minimum for all the tatamis, and the carts of customers left for more than a month (the copy ends on 30 November 2026). Rolled back.
BEGIN;
UPDATE Stock s JOIN Items i ON s.StockItem = i.Id SET s.MinimumQuantity = 10 WHERE i.Sku LIKE 'TAT-%';

DELETE c FROM Carts c JOIN Accounts a ON c.Account = a.Id WHERE a.AccountType = 'customer' AND c.LastUsedAt < '2026-10-31 00:00:00';
ROLLBACK;