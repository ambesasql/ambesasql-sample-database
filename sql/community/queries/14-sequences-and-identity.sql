-- Sequences and identity: OrderNumbers and InvoiceNumbers give numbers without gaps; every Id is AUTO_INCREMENT.
SELECT MIN(OrderNumber) AS FirstOrder, MAX(OrderNumber) AS LastOrder, COUNT(*) AS Orders FROM Orders;

SELECT MIN(InvoiceNumber) AS FirstInvoice, MAX(InvoiceNumber) AS LastInvoice, COUNT(*) AS Invoices FROM Invoices;