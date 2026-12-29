-- Lists: Products.Tags and Shops.OpeningDays are TEXT ARRAY columns.
SELECT Sku, Name, Tags
FROM Products
WHERE 'competition' = ANY (Tags)
ORDER BY Sku;

SELECT Name, CARDINALITY(OpeningDays) AS DaysOpen
FROM Shops
WHERE 'saturday' = ANY (OpeningDays)
ORDER BY Name;