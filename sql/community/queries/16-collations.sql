-- Collations: Customers.LastName is COLLATE es_ES, so the ñ goes after the n and the accents do not move a name.
SELECT DISTINCT LastName
FROM Customers
WHERE LastName >= 'Mu'
ORDER BY LastName
FETCH FIRST 15 ROWS ONLY;