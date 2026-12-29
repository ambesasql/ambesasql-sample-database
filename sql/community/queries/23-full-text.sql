-- Full text: Reviews in Spanish, Products and SupportTickets in English.
SELECT Title, Body, CONTAINS_RANK((Title, Body), 'talla grande') AS Relevance
FROM Reviews
WHERE CONTAINS((Title, Body), 'talla grande -devolución')
ORDER BY Relevance DESC
FETCH FIRST 10 ROWS ONLY;

SELECT Sku, Name
FROM Products
WHERE CONTAINS((Name, Description), 'competition judogi')
ORDER BY Sku;