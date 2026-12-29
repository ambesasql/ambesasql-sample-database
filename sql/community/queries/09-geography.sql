-- Geography: points of shops and clubs, polygons of the delivery zones, with spatial indexes.
-- The three shops nearest to the centre of Valencia, in kilometres:
SELECT Name, ROUND(ST_Distance(Location, ST_Point(-0.3763, 39.4699)) / 1000) AS Km
FROM Shops
ORDER BY ST_Distance(Location, ST_Point(-0.3763, 39.4699))
FETCH FIRST 3 ROWS ONLY;

-- The delivery zones that contain the centre of Valencia, with their area in square kilometres:
SELECT Name, ShippingCost, DeliveryDays, ROUND(ST_Area(Area) / 1000000) AS SquareKm
FROM DeliveryZones
WHERE ST_Contains(Area, ST_Point(-0.3763, 39.4699));

-- The clubs within 20 km of a shop:
SELECT s.Name AS Shop, COUNT(c.Id) AS ClubsWithin20Km
FROM Shops s
JOIN Clubs c ON ST_DWithin(c.Location, s.Location, 20000)
GROUP BY s.Name
ORDER BY ClubsWithin20Km DESC;