-- With the password, the encrypted tables are SQL like any other: JOIN with those that are not encrypted, indexes, ORDER BY.
USE Store PASSWORD 'DrUalcman-Judo-Sample-2026';
SELECT e.FirstName, e.LastName, d.Name AS Department, p.Gross, p.Net, p.TaxWithheld
FROM Payrolls p
JOIN Employees e ON e.Id = p.Employee.Id
JOIN Departments d ON d.Id = e.Department.Id
WHERE p.PayMonth = DATE '2026-11-01'
ORDER BY p.Gross DESC
FETCH FIRST 10 ROWS ONLY;
-- The athletes who were not fit for a tournament
SELECT c.FirstName, c.LastName, t.Name AS Tournament, m.CheckedOn, m.Notes
FROM MedicalChecks m
JOIN Customers c ON c.Id = m.Athlete.Id
JOIN Tournaments t ON t.Id = m.Tournament.Id
WHERE NOT m.Fit
ORDER BY m.CheckedOn DESC
FETCH FIRST 10 ROWS ONLY;
-- Which tables are encrypted
SELECT TABLE_NAME, ENCRYPTED, ROW_COUNT FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_CATALOG = 'Store' AND ENCRYPTED = 'YES' ORDER BY TABLE_NAME;
SELECT CATALOG_NAME, ENCRYPTED, ENCRYPTION_KEY FROM INFORMATION_SCHEMA.SCHEMATA;
