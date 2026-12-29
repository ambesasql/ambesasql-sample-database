-- Row expiry: the TTL of each table, when its next pass runs, and what the access log already moved to its archive.
SELECT JOB_CATALOG, JOB_NAME, JOB_TYPE, SCHEDULE, STATUS, NEXT_RUN
FROM INFORMATION_SCHEMA.JOBS
WHERE JOB_TYPE = 'TTL'
ORDER BY JOB_NAME;
USE Store;
SELECT COUNT(*) AS Archived, MIN(VisitedAt) AS Oldest, MAX(VisitedAt) AS Newest FROM AccessLogArchive;
