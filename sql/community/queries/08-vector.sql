-- VECTOR: each product has a VECTOR:16 that says what it is like, with a vector index. The products most like the competition judogi:
SELECT Sku, Name, ROUND(VECTOR_DISTANCE(Similarity, (SELECT Similarity FROM Products WHERE Sku = 'JG-COMP-750'), COSINE), 4) AS Distance
FROM Products
WHERE Sku <> 'JG-COMP-750'
ORDER BY VECTOR_DISTANCE(Similarity, (SELECT Similarity FROM Products WHERE Sku = 'JG-COMP-750'), COSINE)
FETCH FIRST 5 ROWS ONLY;