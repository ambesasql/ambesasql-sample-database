-- Views: CustomerOrderSummary (each customer with the count and the total of their orders) and ClubMembers.
SELECT * FROM CustomerOrderSummary ORDER BY Total DESC FETCH FIRST 10 ROWS ONLY;

SELECT * FROM ClubMembers ORDER BY Members DESC FETCH FIRST 10 ROWS ONLY;