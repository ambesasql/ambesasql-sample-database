-- Default values: a new product is not discontinued, and a new order takes the next number and a new GUID.
BEGIN;
INSERT INTO Products (Sku, Name, Description, Category, Price, Details, Similarity, Variants, CreatedAt)
VALUES ('JG-COMP-999', 'Sample Competition Judogi 900', 'A judogi added by the example.', 2, 199.90, {"material": "cotton", "weightGrams": 2200},
        VECTOR '[0.8, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0.5, 0.5]',
        [{"Sku": "JG-COMP-999-180-WHT", "SizeCode": "180", "Color": "white", "Barcode": "2999999999999"}], CURRENT_TIMESTAMP)
RETURNING Sku, Discontinued;
ROLLBACK;