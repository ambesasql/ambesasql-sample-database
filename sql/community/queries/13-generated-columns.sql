-- Generated columns: LineTotal of each line, and Subtotal and Total of each order from its lines, kept by the engine.
SELECT OrderNumber, Subtotal, ShippingCost, Total
FROM Orders
ORDER BY Total DESC
FETCH FIRST 10 ROWS ONLY;