-- DrUalcman Enterprises, AmbesaSQL® Pleamar: Headquarters, alone on a second AmbesaSQL® Server, which only receives from Store.

CREATE TABLE DailySales (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    SalesDay DATE NOT NULL,
    Shop TEXT NOT NULL,
    Channel TEXT NOT NULL,
    Orders NUMBER:0 NOT NULL,
    Sales NUMBER:2 NOT NULL,
    ReceivedAt TIMESTAMP NOT NULL,
    UNIQUE (SalesDay, Shop, Channel)
);
COMMENT ON TABLE DailySales IS 'The sales of each day by shop and channel, received from Store by the event DailySalesClosed';

CREATE TABLE TournamentEntrySummaries (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    TournamentName TEXT NOT NULL,
    Category TEXT NOT NULL,
    Entries NUMBER:0 NOT NULL,
    Clubs NUMBER:0 NOT NULL,
    UpdatedAt TIMESTAMP NOT NULL,
    UNIQUE (TournamentName, Category)
);
COMMENT ON TABLE TournamentEntrySummaries IS 'How many athletes and clubs each category of each tournament has, received from Store by the event EntryConfirmed';
