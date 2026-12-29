-- Window functions: the clubs with most bouts won, ranked; and the orders of the customer of order 1043, numbered in time.
SELECT k.Name AS Club, COUNT(*) AS Wins, RANK() OVER (ORDER BY COUNT(*) DESC) AS Place
FROM Bouts b
JOIN TournamentEntries e ON b.Winner = e.Id
JOIN Clubs k ON e.Club = k.Id
GROUP BY k.Name
ORDER BY Place
FETCH FIRST 10 ROWS ONLY;

SELECT Customer.Id AS Customer, OrderNumber, PlacedAt,
       ROW_NUMBER() OVER (PARTITION BY Customer.Id ORDER BY PlacedAt) AS NumberOfTheCustomer,
       SUM(Total) OVER (PARTITION BY Customer.Id ORDER BY PlacedAt) AS SpentSoFar
FROM Orders
WHERE Customer.Id = (SELECT Customer.Id FROM Orders WHERE OrderNumber = 1043)
ORDER BY PlacedAt;