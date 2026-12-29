-- Functions and procedures: a table function, two scalar functions and a procedure.
SELECT * FROM TopSellingProducts(DATE '2026-01-01', DATE '2026-06-30');

SELECT c.FirstName, c.LastName, c.BirthDate, c.WeightKg,
       (SELECT w.Code FROM WeightCategories w WHERE w.Id = WeightCategoryOf(c.Gender, c.BirthDate, c.WeightKg, DATE '2026-11-30')) AS Category
FROM Customers c
WHERE c.Belt = 'black'
ORDER BY c.LastName
FETCH FIRST 10 ROWS ONLY;

SELECT Sku, Price, PriceWithTax(Price, 'es') AS PriceInSpain, PriceWithTax(Price, 'fr') AS PriceInFrance
FROM Products
WHERE Sku = 'JG-COMP-750';