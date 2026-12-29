-- Time zones: the database is in Europe/Madrid, and each city has its own zone.
-- The moment of each shop sale, in the local time of the city of the shop.
SELECT o.OrderNumber, s.Name AS Shop, o.PlacedAt, o.PlacedAt AT TIME ZONE c.TimeZone AS CityTime
FROM Orders o
JOIN Shops s ON o.Shop = s.Id
JOIN Cities c ON s.City = c.Id
ORDER BY o.PlacedAt DESC
FETCH FIRST 10 ROWS ONLY;