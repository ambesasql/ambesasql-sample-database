-- Encryption: Store has a key, and four tables encrypted with it. The password of the sample is public: it is on the site of the sample.
-- Without it, the tables that are not encrypted are read as always, and an encrypted one fails with EncryptionKeyNotOpenException (28000).
USE Store;
SELECT COUNT(*) AS Employees FROM Employees;
SELECT COUNT(*) AS Payrolls FROM Payrolls;
-- The last statement fails with: EncryptionKeyNotOpenException
