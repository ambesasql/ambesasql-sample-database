-- One INSERT per document: an order with its lines, in one statement; the engine numbers it, calculates its totals and owns its lines.
-- Inside a transaction that is rolled back, so that the sample stays as it is.
BEGIN;
INSERT INTO Orders {"Customer": 5, "Channel": "online", "PlacedAt": "2026-11-30 12:00:00+01:00", "Lines": [{"Variant": 12, "Quantity": 1, "UnitPrice": 89.90}, {"Variant": 13, "Quantity": 2, "UnitPrice": 9.95}]}
RETURNING OrderNumber, Subtotal, Total, Lines;
ROLLBACK;