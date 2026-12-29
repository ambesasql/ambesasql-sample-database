-- NOTIFY and LISTEN: Orders_placed, Reviews_flagged and Stock_low notify whoever listens when their statement is committed.
-- In the console ambesasql, one session listens:
LISTEN order_placed;
-- and another one places an order (INSERT INTO Orders {...}); the first one receives order_placed with the order number.
UNLISTEN order_placed;