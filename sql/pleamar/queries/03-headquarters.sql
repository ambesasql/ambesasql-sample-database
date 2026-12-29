-- Headquarters, on its own server, with what Store sent it: the sales of each day and the entries of each tournament.
USE Headquarters;
SELECT SalesDay, SUM(Orders) AS Orders, SUM(Sales) AS Sales
FROM DailySales
GROUP BY SalesDay
ORDER BY SalesDay DESC
FETCH FIRST 7 ROWS ONLY;
SELECT TournamentName, Category, Entries, Clubs FROM TournamentEntrySummaries ORDER BY Entries DESC FETCH FIRST 10 ROWS ONLY;
-- The links to the other server and their state: CONNECTED, or why not
SELECT LINK_NAME, SOURCE_SERVER, SOURCE_DATABASE, SOURCE_EVENT, STATUS, RECEIVED, ALERT_CHANNEL FROM INFORMATION_SCHEMA.EVENT_LINKS;
-- The alerts of the queues, as an application of Headquarters hears them
LISTEN event_alerts;
