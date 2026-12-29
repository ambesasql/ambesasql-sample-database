-- DrUalcman Enterprises, AmbesaSQL® Pleamar: what Store needs on AmbesaSQL® Server, run once by its owner or procurator after the copy is
-- restored there. GRANT is a statement of the server (the embedded engine that builds the copies has no users nor permissions), so it is not
-- in the copy: without it, the links of Headquarters get 'REFUSED' and Store queues nothing for them.
-- Each GRANT needs the server name of Headquarters (its ServerName, 'headquarters'), the key its links subscribe with, and the channel where an
-- application of Store hears the alerts of the queue: one listens with LISTEN event_alerts.
USE Store;
GRANT SELECT ON EVENT DailySalesClosed TO DATABASE Headquarters AT SERVER 'headquarters'
    PASSWORD 'Judo-Daily-Sales-Link-2026' ALERT NOTIFY event_alerts;
GRANT SELECT ON EVENT EntryConfirmed TO DATABASE Headquarters AT SERVER 'headquarters'
    PASSWORD 'Judo-Tournament-Entries-Link-2026' ALERT NOTIFY event_alerts;
