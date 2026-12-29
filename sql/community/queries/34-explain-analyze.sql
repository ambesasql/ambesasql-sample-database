-- EXPLAIN and EXPLAIN ANALYZE: the plan of a query, and the same plan run, with its rows and times.
EXPLAIN ANALYZE SELECT OrderNumber, Total FROM Orders WHERE Status = 'placed';