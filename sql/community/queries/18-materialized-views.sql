-- Materialized views: MonthlySales is refreshed by hand; ProductRatings is REFRESH IMMEDIATE, always up to date.
REFRESH MATERIALIZED VIEW MonthlySales;

SELECT SalesMonth, Channel, Orders, Sales FROM MonthlySales ORDER BY SalesMonth DESC, Channel FETCH FIRST 9 ROWS ONLY;

SELECT r.Product, p.Name, r.Reviews, ROUND(r.Average, 2) AS Average
FROM ProductRatings r
JOIN Products p ON p.Id = r.Product
WHERE r.Reviews >= 3
ORDER BY r.Average DESC, r.Reviews DESC
FETCH FIRST 10 ROWS ONLY;