-- The monthly closing that the job MonthlyClosing writes on the first of each month, from Store and Warehouse.
USE Store;
SELECT ClosingMonth, OrderCount, SalesTotal, ReturnCount, PurchaseOrderCount, PurchasesTotal, ShipmentCount
FROM MonthlyClosings
ORDER BY ClosingMonth DESC
FETCH FIRST 12 ROWS ONLY;