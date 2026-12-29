-- The log of the jobs: each run, when it started and ended, and its error if it had one.
-- May return no rows: on a copy just restored, until the jobs run for the first time.
USE Store;
SELECT JOB_NAME, STARTED_AT, ENDED_AT, OUTCOME, ATTEMPT, ROWS_AFFECTED, ERROR
FROM INFORMATION_SCHEMA.JOB_RUNS
ORDER BY STARTED_AT DESC
FETCH FIRST 20 ROWS ONLY;