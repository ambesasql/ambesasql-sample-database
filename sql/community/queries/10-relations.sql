-- Relations ITEM and ARRAY: an order points to its customer and owns its lines. A result gives them nested, with no JOIN.
SELECT OrderNumber, Customer, Lines
FROM Orders
WHERE OrderNumber = 1043;

-- A path reads through a relation:
SELECT OrderNumber, Customer.FirstName AS FirstName, Customer.Club.Name AS Club, Lines[1].Variant.Sku AS FirstSku
FROM Orders
WHERE OrderNumber = 1043;