-- The log of the events: what each database sent, received and did, and whether any logic failed.
USE Store;
SELECT LOGGED_AT, ACTION, EVENT_NAME, SOURCE_DATABASE, LINK_NAME, TARGET_DATABASE, HOPS, ERROR
FROM INFORMATION_SCHEMA.EVENT_LOG
ORDER BY LOGGED_AT DESC
FETCH FIRST 10 ROWS ONLY;
USE Warehouse;
-- What failed or found its link down.
-- May return no rows: when every event did its logic, which is what a healthy copy shows.
SELECT LOGGED_AT, ACTION, EVENT_NAME, LINK_NAME, ATTEMPTS, ERROR
FROM INFORMATION_SCHEMA.EVENT_LOG
WHERE ACTION IN ('FAILED', 'DOWN')
ORDER BY LOGGED_AT DESC;
-- What waits to leave, for each link
SELECT EVENT_NAME, LINK_CATALOG, LINK_NAME, PENDING, OLDEST_AT, IS_DOWN, LAST_ERROR
FROM INFORMATION_SCHEMA.EVENT_QUEUE;
