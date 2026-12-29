-- Transactions: two orders and a change of stock, all or nothing. ROLLBACK leaves the sample as it was; COMMIT would keep the three.
BEGIN;
INSERT INTO Orders {"Customer": 7, "Channel": "online", "PlacedAt": "2026-11-30 18:00:00+01:00", "Lines": [{"Variant": 20, "Quantity": 1, "UnitPrice": 45.90}]};
INSERT INTO Orders {"Customer": 8, "Channel": "online", "PlacedAt": "2026-11-30 18:05:00+01:00", "Lines": [{"Variant": 21, "Quantity": 2, "UnitPrice": 12.95}]};
SELECT COUNT(*) AS OrdersOfTheLastDay FROM Orders WHERE PlacedAt >= '2026-11-30 00:00:00+01:00';
ROLLBACK;
SELECT COUNT(*) AS OrdersOfTheLastDay FROM Orders WHERE PlacedAt >= '2026-11-30 00:00:00+01:00';