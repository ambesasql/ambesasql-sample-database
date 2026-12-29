-- What a job will do, before its hour: jobs are never run by hand, and EXPLAIN JOB says when it runs and what it does.
USE Warehouse;
EXPLAIN JOB MorningReplenishment;

USE Store;
EXPLAIN JOB MonthlyClosing;
