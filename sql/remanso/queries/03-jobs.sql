-- Jobs: every job of both databases, with its schedule, its next run and how its last run went.
SELECT JOB_CATALOG, JOB_NAME, SCHEDULE, STATUS, NEXT_RUN, LAST_RESULT, JOB_COMMENT
FROM INFORMATION_SCHEMA.JOBS
WHERE JOB_TYPE = 'USER'
ORDER BY JOB_CATALOG, JOB_NAME;