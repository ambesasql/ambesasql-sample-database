-- Dates and times with a mask: Customers.BirthDate is DATE:dd/MM/yyyy and Shops.OpensAt is TIME:HH:mm.
-- A condition writes the date in ISO; the result gives it with the mask of its column.
SELECT FirstName, LastName, BirthDate
FROM Customers
WHERE BirthDate >= '2008-01-01'
ORDER BY BirthDate
FETCH FIRST 10 ROWS ONLY;

SELECT Name, OpensAt, ClosesAt, OpeningDays
FROM Shops
ORDER BY Name;