-- DrUalcman Enterprises, AmbesaSQL® Pleamar: the links of Headquarters to the events of Store, on the server store-server.
-- The keys are those of the GRANT of Store; an application of Headquarters listens to event_alerts, to know before a queue fills up.

CREATE EVENT LINK ReceiveDailySales
FROM 'store-server:7151' DATABASE Store EVENT DailySalesClosed
PASSWORD 'Judo-Daily-Sales-Link-2026' ALERT NOTIFY event_alerts
AS MERGE INTO DailySales d
   USING (SELECT j.SalesDay, j.Shop, j.Channel, j.Orders, j.Sales
          FROM JSON_TABLE(@data, '$[*]' COLUMNS (
              SalesDay DATE PATH '$.salesDay',
              Shop TEXT PATH '$.shop',
              Channel TEXT PATH '$.channel',
              Orders NUMBER:0 PATH '$.orders',
              Sales NUMBER:2 PATH '$.sales')) AS j) AS s
   ON d.SalesDay = s.SalesDay AND d.Shop = s.Shop AND d.Channel = s.Channel
   WHEN MATCHED THEN UPDATE SET Orders = s.Orders, Sales = s.Sales, ReceivedAt = CURRENT_TIMESTAMP
   WHEN NOT MATCHED THEN INSERT (SalesDay, Shop, Channel, Orders, Sales, ReceivedAt)
       VALUES (s.SalesDay, s.Shop, s.Channel, s.Orders, s.Sales, CURRENT_TIMESTAMP);

CREATE EVENT LINK ReceiveEntries
FROM 'store-server:7151' DATABASE Store EVENT EntryConfirmed
PASSWORD 'Judo-Tournament-Entries-Link-2026' ALERT NOTIFY event_alerts
AS MERGE INTO TournamentEntrySummaries t
   USING (SELECT j.TournamentName, j.Category, j.Entries, j.Clubs
          FROM JSON_TABLE(@data, '$[*]' COLUMNS (
              TournamentName TEXT PATH '$.tournamentName',
              Category TEXT PATH '$.category',
              Entries NUMBER:0 PATH '$.entries',
              Clubs NUMBER:0 PATH '$.clubs')) AS j) AS s
   ON t.TournamentName = s.TournamentName AND t.Category = s.Category
   WHEN MATCHED THEN UPDATE SET Entries = s.Entries, Clubs = s.Clubs, UpdatedAt = CURRENT_TIMESTAMP
   WHEN NOT MATCHED THEN INSERT (TournamentName, Category, Entries, Clubs, UpdatedAt)
       VALUES (s.TournamentName, s.Category, s.Entries, s.Clubs, CURRENT_TIMESTAMP);
