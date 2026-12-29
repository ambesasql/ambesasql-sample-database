-- Backup: the whole database to a zip, which RESTORE DATABASE DrUalcman FROM '...' brings back (after DROP DATABASE DrUalcman, in Community).
-- The path is a full one, of the machine of the engine: on Linux, for example, '/var/backups/DrUalcman-example-copy.zip'.
BACKUP DATABASE DrUalcman TO 'C:\Backups\DrUalcman-example-copy.zip';