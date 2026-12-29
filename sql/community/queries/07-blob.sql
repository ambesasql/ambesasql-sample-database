-- BLOB: the photos of a product, owned by it. A result gives each photo nested in its product, its bytes in base64.
SELECT Sku, Name, Photos
FROM Products
WHERE Sku = 'JG-COMP-750';

SELECT p.Sku, OCTET_LENGTH(f.Photo) AS PhotoBytes
FROM Products p
CROSS JOIN UNNEST(p.Photos) AS f
WHERE p.Sku = 'JG-COMP-750';