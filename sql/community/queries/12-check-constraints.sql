-- CHECK, also over the children: an order needs at least one line (CHECK (COUNT(Lines.Id) >= 1)).
-- The last statement fails with: breaks check constraint
INSERT INTO Orders (Customer, Channel, PlacedAt, Lines) VALUES (5, 'online', CURRENT_TIMESTAMP, []);