-- DrUalcman Enterprises, AmbesaSQL® Pleamar: what Store adds to the tables of Marea (sql/marea/Store.sql), which it runs first.
-- Store of Pleamar is created with PASSWORD (only the key: its tables stay readable unless they say ENCRYPTED). The four tables with personal
-- data are ENCRYPTED; nothing that runs alone (a trigger of a table that is not encrypted, a job, a TTL, an event) ever reads them.

CREATE TABLE Payrolls (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Employee ITEM REFERENCES Employees NOT NULL,
    PayMonth DATE NOT NULL,
    Gross NUMBER:2 NOT NULL,
    Net NUMBER:2 NOT NULL,
    TaxWithheld NUMBER:2 NOT NULL,
    UNIQUE (Employee, PayMonth),
    CHECK (Net > 0 AND Net <= Gross),
    CHECK (TaxWithheld >= 0)
) ENCRYPTED;
COMMENT ON TABLE Payrolls IS 'The payroll of each employee for each month, encrypted';

CREATE TABLE BankAccounts (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Employee ITEM REFERENCES Employees NOT NULL,
    Iban TEXT NOT NULL UNIQUE,
    Holder TEXT NOT NULL,
    CHECK (REGEXP_LIKE(Iban, '^[A-Z]{2}[0-9]{2}[A-Z0-9]{10,30}$'))
) ENCRYPTED;
COMMENT ON TABLE BankAccounts IS 'The bank account where each employee is paid, encrypted';

CREATE TABLE MedicalChecks (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Athlete ITEM REFERENCES Customers NOT NULL,
    Tournament ITEM REFERENCES Tournaments NOT NULL,
    CheckedOn DATE NOT NULL,
    Fit BOOLEAN NOT NULL,
    Notes TEXT,
    UNIQUE (Athlete, Tournament)
) ENCRYPTED;
COMMENT ON TABLE MedicalChecks IS 'The medical check of each athlete before a tournament, encrypted';

CREATE TABLE PaymentCards (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Customer ITEM REFERENCES Customers NOT NULL,
    Token TEXT NOT NULL UNIQUE,
    LastDigits TEXT NOT NULL,
    ExpiresOn DATE NOT NULL,
    CHECK (REGEXP_LIKE(LastDigits, '^[0-9]{4}$'))
) ENCRYPTED;
COMMENT ON TABLE PaymentCards IS 'The cards behind the Payment of the orders, kept as the token of the payment provider, encrypted';

-- What Store sends to Headquarters, on another server: never a row of an encrypted table.

-- The sales of a day, by shop and channel
CREATE EVENT DailySalesClosed (@day DATE) AS
SELECT @day AS SalesDay, COALESCE(o.Shop.Name, 'Online') AS Shop, o.Channel, COUNT(*) AS Orders, SUM(o.Total) AS Sales
FROM Orders o
WHERE o.PlacedAt >= CAST(@day AS TIMESTAMP) AND o.PlacedAt < CAST(@day + INTERVAL '1' DAY AS TIMESTAMP) AND o.Status <> 'cancelled'
GROUP BY COALESCE(o.Shop.Name, 'Online'), o.Channel;

-- How many athletes and clubs a category of a tournament has, after each entry
CREATE EVENT EntryConfirmed (@id NUMBER:0) AS
SELECT t.Name AS TournamentName, c.Code AS Category, COUNT(*) AS Entries, COUNT(DISTINCT e.Club.Id) AS Clubs
FROM TournamentEntries e
JOIN Tournaments t ON t.Id = e.Tournament.Id
JOIN WeightCategories c ON c.Id = e.Category.Id
WHERE e.Tournament.Id = (SELECT Tournament.Id FROM TournamentEntries WHERE Id = @id)
  AND e.Category.Id = (SELECT Category.Id FROM TournamentEntries WHERE Id = @id)
GROUP BY t.Name, c.Code;
