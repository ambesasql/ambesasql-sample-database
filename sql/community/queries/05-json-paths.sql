-- JSON and JSON paths: Products.Details, Orders.Payment and Customers.Preferences are JSON, read with a path.
SELECT Sku, Name, Details.material AS Material, Details.weightGsm AS FabricGsm
FROM Products
WHERE Details.approvedForCompetition = TRUE AND Details.weightGsm IS NOT NULL
ORDER BY Details.weightGsm DESC;

SELECT Payment.paidWith AS PaidWith, COUNT(*) AS Orders
FROM Orders
GROUP BY Payment.paidWith
ORDER BY Orders DESC;