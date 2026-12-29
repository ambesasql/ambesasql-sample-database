-- DrUalcman Enterprises, AmbesaSQL® Pleamar: Store sends its two events to Headquarters, on another server. The GRANT that gives them to
-- Headquarters is run on the server after restoring (Store.Server.sql).

CREATE TRIGGER TournamentEntries_send_confirmed
    AFTER INSERT ON TournamentEntries
    FOR EACH ROW
    SEND EVENT EntryConfirmed (NEW.Id);

CREATE JOB CloseDailySales
SCHEDULE EVERY INTERVAL '1' DAY STARTS TIMESTAMP '2024-01-02 00:30:00'
SEND EVENT DailySalesClosed (CURRENT_DATE - INTERVAL '1' DAY);
COMMENT ON JOB CloseDailySales IS 'Every night, the sales of the day before to Headquarters, on another server';
