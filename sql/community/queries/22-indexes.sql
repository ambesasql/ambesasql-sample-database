-- Indexes: by a relation with INCLUDE, partial, by an expression and by a JSON path. EXPLAIN says which one a query uses.
EXPLAIN SELECT PlacedAt, Total FROM Orders WHERE Customer.Id = 5;

EXPLAIN SELECT OrderNumber FROM Orders WHERE Status = 'placed';

EXPLAIN SELECT Id FROM Accounts WHERE LOWER(Email) = 'nobody@example.com';

EXPLAIN SELECT Sku FROM Products WHERE Details.material = 'cotton';