-- DrUalcman Enterprises: the tables of the shop (Store), from AmbesaSQL® Community.
-- In Community they go into the one database, DrUalcman; in the paid editions, into Store.
-- The model and what each table shows are in MODEL.md. What reacts to new writes (audit, stock, notifications) is in Store.Automation.sql,
-- created after the history is loaded.

-- People, clubs and places

CREATE TABLE Countries (
    Code TEXT PRIMARY KEY,
    Name TEXT NOT NULL UNIQUE,
    VatPercent NUMBER:1 NOT NULL,
    CHECK (LENGTH(Code) = 2),
    CHECK (VatPercent BETWEEN 0 AND 30)
);
COMMENT ON TABLE Countries IS 'The countries where DrUalcman Enterprises sells, with their VAT';

CREATE TABLE Cities (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Country ITEM REFERENCES Countries NOT NULL,
    Name TEXT NOT NULL,
    Location GEOGRAPHY:POINT NOT NULL,
    TimeZone TEXT NOT NULL,
    UNIQUE (Country, Name)
);
COMMENT ON TABLE Cities IS 'Real cities, with their coordinates and their time zone';
CREATE SPATIAL INDEX Cities_location ON Cities (Location);

CREATE TABLE Addresses (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Street TEXT NOT NULL,
    PostalCode TEXT NOT NULL,
    City ITEM REFERENCES Cities NOT NULL,
    Location GEOGRAPHY:POINT
);
COMMENT ON TABLE Addresses IS 'An address, owned by the club, customer or shop that points to it';

CREATE TABLE Clubs (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Name TEXT NOT NULL UNIQUE,
    City ITEM REFERENCES Cities NOT NULL,
    Address ITEM REFERENCES Addresses ON DELETE CASCADE NOT NULL,
    Location GEOGRAPHY:POINT NOT NULL,
    DojoAreaSquareMeters NUMBER:1 NOT NULL,
    FoundedOn DATE NOT NULL,
    CHECK (DojoAreaSquareMeters > 0)
);
COMMENT ON TABLE Clubs IS 'The judo clubs that buy for their members and fit out their dojos';
CREATE SPATIAL INDEX Clubs_location ON Clubs (Location);

CREATE TABLE Customers (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    FirstName TEXT NOT NULL,
    LastName TEXT COLLATE es_ES NOT NULL,
    Email TEXT NOT NULL UNIQUE,
    Phone TEXT,
    BirthDate DATE:dd/MM/yyyy NOT NULL,
    Gender TEXT NOT NULL,
    Belt TEXT NOT NULL,
    Dan NUMBER:0,
    WeightKg NUMBER:1,
    Club ITEM REFERENCES Clubs ON DELETE SET NULL,
    Address ITEM REFERENCES Addresses ON DELETE CASCADE NOT NULL,
    Preferences JSON,
    Tags TEXT ARRAY,
    CreatedAt TIMESTAMP NOT NULL,
    CHECK (Belt IN ('white', 'yellow', 'orange', 'green', 'blue', 'brown', 'black')),
    CHECK (Dan IS NULL OR (Belt = 'black' AND Dan BETWEEN 1 AND 10)),
    CHECK (Gender IN ('F', 'M'))
);
COMMENT ON TABLE Customers IS 'The customers: judokas, parents and coaches, with their belt and their club';

CREATE TRIGGER Customers_normalize
    BEFORE INSERT OR UPDATE ON Customers
    FOR EACH ROW
    BEGIN ATOMIC
        SET NEW.Email = LOWER(TRIM(NEW.Email));
        SET NEW.FirstName = TRIM(NEW.FirstName);
        SET NEW.LastName = TRIM(NEW.LastName);
    END;

-- Staff

CREATE TABLE Departments (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Name TEXT NOT NULL UNIQUE
);
COMMENT ON TABLE Departments IS 'The departments of the company';

CREATE TABLE Shops (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Name TEXT NOT NULL UNIQUE,
    City ITEM REFERENCES Cities NOT NULL,
    Address ITEM REFERENCES Addresses ON DELETE CASCADE NOT NULL,
    Location GEOGRAPHY:POINT NOT NULL,
    OpensAt TIME:HH:mm NOT NULL,
    ClosesAt TIME:HH:mm NOT NULL,
    OpeningDays TEXT ARRAY NOT NULL,
    CHECK (OpensAt < ClosesAt)
);
COMMENT ON TABLE Shops IS 'The shops of DrUalcman Enterprises, with their opening hours';
CREATE SPATIAL INDEX Shops_location ON Shops (Location);

CREATE TABLE Employees (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    FirstName TEXT NOT NULL,
    LastName TEXT COLLATE es_ES NOT NULL,
    Email TEXT NOT NULL UNIQUE,
    Department ITEM REFERENCES Departments NOT NULL,
    Shop ITEM REFERENCES Shops,
    Manager ITEM REFERENCES Employees,
    HiredOn DATE NOT NULL
);
COMMENT ON TABLE Employees IS 'The employees, each with their department, their shop and their manager';

-- Accounts

CREATE TABLE Accounts (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Email TEXT NOT NULL,
    Secret PASSWORD:PBKDF2 NOT NULL,
    AccountType TEXT NOT NULL,
    Customer ITEM REFERENCES Customers,
    Employee ITEM REFERENCES Employees,
    LastSignInAt TIMESTAMP,
    CHECK (AccountType IN ('customer', 'club', 'staff', 'admin'))
);
COMMENT ON TABLE Accounts IS 'The accounts of the web shop, with their password kept as a PBKDF2 hash';
CREATE UNIQUE INDEX Accounts_email_key ON Accounts ((LOWER(Email)));

-- A CHECK cannot read the key of a relation yet, so the rules on the keys of a row are triggers (MODEL.md, section 3).
CREATE TRIGGER Accounts_customer_or_employee
    BEFORE INSERT OR UPDATE ON Accounts
    FOR EACH ROW
    WHEN ((NEW.Customer.Id IS NULL) = (NEW.Employee.Id IS NULL))
    SIGNAL SQLSTATE '45001' SET MESSAGE_TEXT = 'An account belongs either to a customer or to an employee';

-- The catalogue

CREATE TABLE Categories (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Name TEXT NOT NULL,
    Slug TEXT NOT NULL UNIQUE,
    Parent ITEM REFERENCES Categories
);
COMMENT ON TABLE Categories IS 'The tree of the catalogue: judogis, belts, mats, protections, referee equipment...';

CREATE TABLE ProductVariants (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Sku TEXT NOT NULL UNIQUE,
    SizeCode TEXT NOT NULL,
    Color TEXT NOT NULL,
    ExtraPrice NUMBER:2 NOT NULL DEFAULT 0,
    Barcode TEXT NOT NULL UNIQUE,
    CHECK (REGEXP_LIKE(Barcode, '^[0-9]{13}$')),
    CHECK (Color IN ('white', 'yellow', 'orange', 'green', 'blue', 'brown', 'black', 'red', 'grey'))
);
COMMENT ON TABLE ProductVariants IS 'Each size and colour of a product, owned by its product';

CREATE TABLE ProductPhotos (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Photo BLOB NOT NULL,
    Caption TEXT NOT NULL,
    SortOrder NUMBER:0 NOT NULL
);
COMMENT ON TABLE ProductPhotos IS 'The photos of a product, owned by its product';

CREATE TABLE Products (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Sku TEXT NOT NULL UNIQUE,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL,
    Category ITEM REFERENCES Categories NOT NULL,
    Price NUMBER:2 NOT NULL,
    Details JSON NOT NULL,
    Tags TEXT ARRAY,
    Similarity VECTOR:16 NOT NULL,
    Discontinued BOOLEAN NOT NULL DEFAULT FALSE,
    Variants ARRAY REFERENCES ProductVariants ON DELETE CASCADE NOT NULL,
    Photos ARRAY REFERENCES ProductPhotos ON DELETE CASCADE,
    CreatedAt TIMESTAMP NOT NULL,
    CHECK (Price >= 0),
    CHECK (Details IS JSON OBJECT)
);
COMMENT ON TABLE Products IS 'The catalogue, each product with its variants and photos inside';
CREATE INDEX Products_material ON Products ((Details.material));
CREATE FULLTEXT INDEX Products_text ON Products (Name, Description) LANGUAGE en;
CREATE VECTOR INDEX Products_similarity ON Products (Similarity) DISTANCE COSINE;

CREATE TABLE PriceHistory (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Product ITEM REFERENCES Products NOT NULL,
    OldPrice NUMBER:2 NOT NULL,
    NewPrice NUMBER:2 NOT NULL,
    ChangedAt TIMESTAMP NOT NULL
);
COMMENT ON TABLE PriceHistory IS 'Every change of the price of a product, written by the trigger Products_audit_price';

CREATE TABLE Reviews (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Product ITEM REFERENCES Products NOT NULL,
    Customer ITEM REFERENCES Customers NOT NULL,
    Rating NUMBER:0 NOT NULL,
    Title TEXT NOT NULL,
    Body TEXT NOT NULL,
    Flagged BOOLEAN NOT NULL DEFAULT FALSE,
    CreatedAt TIMESTAMP NOT NULL,
    CHECK (Rating BETWEEN 1 AND 5),
    UNIQUE (Product, Customer)
);
COMMENT ON TABLE Reviews IS 'What the customers say of the products, in Spanish';
CREATE FULLTEXT INDEX Reviews_text ON Reviews (Title, Body) LANGUAGE es;

CREATE TABLE Promotions (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Code TEXT NOT NULL UNIQUE,
    DiscountPercent NUMBER:0 NOT NULL,
    ValidFrom DATE NOT NULL,
    ValidTo DATE NOT NULL,
    Products ARRAY REFERENCES Products,
    CHECK (DiscountPercent BETWEEN 1 AND 70),
    CHECK (ValidFrom < ValidTo)
);
COMMENT ON TABLE Promotions IS 'Discount codes, each for a list of products it does not own';

-- Shops and sales

CREATE TABLE DeliveryZones (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Name TEXT NOT NULL UNIQUE,
    Area GEOGRAPHY:POLYGON NOT NULL,
    ShippingCost NUMBER:2 NOT NULL,
    DeliveryDays NUMBER:0 NOT NULL,
    CHECK (ShippingCost >= 0),
    CHECK (DeliveryDays BETWEEN 1 AND 15)
);
COMMENT ON TABLE DeliveryZones IS 'The areas the company delivers to, with what it costs and how long it takes';
CREATE SPATIAL INDEX DeliveryZones_area ON DeliveryZones (Area);

CREATE TABLE CartLines (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Variant ITEM REFERENCES ProductVariants NOT NULL,
    Quantity NUMBER:0 NOT NULL,
    CHECK (Quantity > 0)
);
COMMENT ON TABLE CartLines IS 'A line of a cart, owned by its cart';

CREATE TABLE Carts (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Account ITEM REFERENCES Accounts NOT NULL,
    CreatedAt TIMESTAMP NOT NULL,
    LastUsedAt TIMESTAMP NOT NULL,
    Lines ARRAY REFERENCES CartLines ON DELETE CASCADE
);
COMMENT ON TABLE Carts IS 'The carts of the web shop that were never turned into an order';

CREATE SEQUENCE OrderNumbers START WITH 1001;
CREATE SEQUENCE InvoiceNumbers START WITH 1;

CREATE TABLE OrderLines (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Variant ITEM REFERENCES ProductVariants NOT NULL,
    Quantity NUMBER:0 NOT NULL,
    UnitPrice NUMBER:2 NOT NULL,
    DiscountPercent NUMBER:0 NOT NULL DEFAULT 0,
    LineTotal NUMBER:2 GENERATED ALWAYS AS (ROUND(Quantity * UnitPrice * (100 - DiscountPercent) / 100, 2)) STORED,
    CHECK (Quantity > 0),
    CHECK (DiscountPercent BETWEEN 0 AND 70)
);
COMMENT ON TABLE OrderLines IS 'A line of an order, owned by its order, with its total calculated by the engine';

CREATE TABLE Orders (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    OrderNumber NUMBER:0 NOT NULL UNIQUE DEFAULT NEXT VALUE FOR OrderNumbers,
    PublicId GUID NOT NULL UNIQUE DEFAULT GEN_RANDOM_UUID(),
    Customer ITEM REFERENCES Customers NOT NULL,
    Club ITEM REFERENCES Clubs,
    Channel TEXT NOT NULL,
    Shop ITEM REFERENCES Shops,
    Status TEXT NOT NULL DEFAULT 'placed',
    PlacedAt TIMESTAMP NOT NULL INDEXED,
    ShippingAddress ITEM REFERENCES Addresses,
    DeliveryZone ITEM REFERENCES DeliveryZones,
    ShippingCost NUMBER:2 NOT NULL DEFAULT 0,
    Promotion ITEM REFERENCES Promotions,
    Payment JSON,
    Lines ARRAY REFERENCES OrderLines ON DELETE CASCADE NOT NULL,
    Subtotal NUMBER:2 GENERATED ALWAYS AS (SUM(Lines.LineTotal)) STORED,
    Total NUMBER:2 GENERATED ALWAYS AS (SUM(Lines.LineTotal) + ShippingCost) STORED,
    CHECK (COUNT(Lines.Id) >= 1),
    CHECK (Channel IN ('online', 'shop', 'club')),
    CHECK (Status IN ('placed', 'paid', 'shipped', 'delivered', 'cancelled', 'returned')),
    CHECK (ShippingCost >= 0)
);
COMMENT ON TABLE Orders IS 'The orders, each with its lines inside and its totals calculated by the engine';
CREATE INDEX Orders_customer_placed ON Orders (Customer.Id, PlacedAt) INCLUDE (Total);
CREATE INDEX Orders_placed_only ON Orders (Status) WHERE Status = 'placed';

CREATE TRIGGER Orders_shop_for_the_shop_channel
    BEFORE INSERT OR UPDATE ON Orders
    FOR EACH ROW
    WHEN (NEW.Channel = 'shop' AND NEW.Shop.Id IS NULL)
    SIGNAL SQLSTATE '45002' SET MESSAGE_TEXT = 'An order of the channel shop needs its shop';

CREATE TABLE Invoices (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    InvoiceNumber NUMBER:0 NOT NULL UNIQUE DEFAULT NEXT VALUE FOR InvoiceNumbers,
    SalesOrder ITEM REFERENCES Orders NOT NULL,
    Club ITEM REFERENCES Clubs,
    IssuedAt TIMESTAMP NOT NULL,
    TaxRate NUMBER:2 NOT NULL,
    TaxAmount NUMBER:2 NOT NULL,
    Total NUMBER:2 NOT NULL,
    UNIQUE (SalesOrder)
);
COMMENT ON TABLE Invoices IS 'The invoices, issued for the orders of the clubs and for whoever asks for one';

CREATE TABLE OrderReturns (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    SalesOrder ITEM REFERENCES Orders NOT NULL,
    Line ITEM REFERENCES OrderLines NOT NULL,
    Reason TEXT NOT NULL,
    ExchangeVariant ITEM REFERENCES ProductVariants,
    Status TEXT NOT NULL DEFAULT 'requested',
    RequestedAt TIMESTAMP NOT NULL,
    ResolvedAt TIMESTAMP,
    UNIQUE (Line),
    CHECK (Reason IN ('size', 'defect', 'changed-mind')),
    CHECK (Status IN ('requested', 'received', 'refunded', 'exchanged', 'rejected'))
);
COMMENT ON TABLE OrderReturns IS 'The returns of a line of an order, refunded or exchanged for another size';

CREATE TRIGGER Returns_exchange_only_for_the_size
    BEFORE INSERT OR UPDATE ON OrderReturns
    FOR EACH ROW
    WHEN (NEW.Reason <> 'size' AND NEW.ExchangeVariant.Id IS NOT NULL)
    SIGNAL SQLSTATE '45003' SET MESSAGE_TEXT = 'Only a return for the size is exchanged for another variant';

CREATE TABLE BackInStockAlerts (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Customer ITEM REFERENCES Customers NOT NULL,
    Variant ITEM REFERENCES ProductVariants NOT NULL,
    CreatedAt TIMESTAMP NOT NULL,
    NotifiedAt TIMESTAMP,
    UNIQUE (Customer, Variant)
);
COMMENT ON TABLE BackInStockAlerts IS 'Customers waiting for a variant to be in stock again';

CREATE TABLE Surveys (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    SalesOrder ITEM REFERENCES Orders NOT NULL,
    SentAt TIMESTAMP NOT NULL,
    AnsweredAt TIMESTAMP,
    Score NUMBER:0,
    Remarks TEXT,
    UNIQUE (SalesOrder),
    CHECK (Score BETWEEN 0 AND 10)
);
COMMENT ON TABLE Surveys IS 'The survey sent when an order is shipped, and its answer';

-- Tournaments

CREATE TABLE Venues (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Name TEXT NOT NULL UNIQUE,
    City ITEM REFERENCES Cities NOT NULL,
    Location GEOGRAPHY:POINT NOT NULL,
    Capacity NUMBER:0 NOT NULL,
    Mats NUMBER:0 NOT NULL,
    CHECK (Mats BETWEEN 1 AND 12)
);
COMMENT ON TABLE Venues IS 'The sports halls where the tournaments take place';

CREATE TABLE WeightCategories (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Code TEXT NOT NULL UNIQUE,
    Gender TEXT NOT NULL,
    AgeGroup TEXT NOT NULL,
    MinKg NUMBER:1 NOT NULL,
    MaxKg NUMBER:1,
    CHECK (Gender IN ('F', 'M')),
    CHECK (AgeGroup IN ('U15', 'U18', 'U21', 'Senior', 'Veteran')),
    CHECK (MaxKg IS NULL OR MinKg < MaxKg)
);
COMMENT ON TABLE WeightCategories IS 'The weight categories of each gender and age group: over MinKg and up to MaxKg';

CREATE FUNCTION AgeGroupOf(@BirthDate DATE, @OnDay DATE) RETURNS TEXT
    DETERMINISTIC
    RETURN CASE
        WHEN EXTRACT(YEAR FROM @OnDay) - EXTRACT(YEAR FROM @BirthDate) < 15 THEN 'U15'
        WHEN EXTRACT(YEAR FROM @OnDay) - EXTRACT(YEAR FROM @BirthDate) < 18 THEN 'U18'
        WHEN EXTRACT(YEAR FROM @OnDay) - EXTRACT(YEAR FROM @BirthDate) < 21 THEN 'U21'
        WHEN EXTRACT(YEAR FROM @OnDay) - EXTRACT(YEAR FROM @BirthDate) < 35 THEN 'Senior'
        ELSE 'Veteran'
    END;

CREATE FUNCTION WeightCategoryOf(@Gender TEXT, @BirthDate DATE, @WeightKg NUMBER:1, @OnDay DATE) RETURNS NUMBER:0
    READS SQL DATA
    RETURN (SELECT Id FROM WeightCategories
            WHERE Gender = @Gender AND AgeGroup = AgeGroupOf(@BirthDate, @OnDay) AND @WeightKg > MinKg AND (MaxKg IS NULL OR @WeightKg <= MaxKg));

CREATE TABLE Tournaments (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Name TEXT NOT NULL UNIQUE,
    Venue ITEM REFERENCES Venues NOT NULL,
    StartsOn DATE NOT NULL,
    EndsOn DATE NOT NULL,
    Tier TEXT NOT NULL,
    EntryFee NUMBER:2 NOT NULL,
    Categories ARRAY REFERENCES WeightCategories NOT NULL,
    Sponsored BOOLEAN NOT NULL DEFAULT FALSE,
    CHECK (StartsOn <= EndsOn),
    CHECK (Tier IN ('club', 'regional', 'national', 'international')),
    CHECK (EntryFee >= 0)
);
COMMENT ON TABLE Tournaments IS 'The tournaments the company organises or sponsors, with the categories they hold';

CREATE TABLE TournamentReservations (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Tournament ITEM REFERENCES Tournaments NOT NULL,
    Athlete ITEM REFERENCES Customers NOT NULL,
    Category ITEM REFERENCES WeightCategories NOT NULL,
    ReservedAt TIMESTAMP NOT NULL,
    UNIQUE (Tournament, Athlete)
);
COMMENT ON TABLE TournamentReservations IS 'A place in a tournament held until it is paid';

CREATE TABLE TournamentEntries (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Tournament ITEM REFERENCES Tournaments NOT NULL,
    Athlete ITEM REFERENCES Customers NOT NULL,
    Category ITEM REFERENCES WeightCategories NOT NULL,
    Club ITEM REFERENCES Clubs,
    Fee NUMBER:2 NOT NULL,
    EnteredAt TIMESTAMP NOT NULL,
    UNIQUE (Tournament, Athlete)
);
COMMENT ON TABLE TournamentEntries IS 'The athletes entered in a tournament, each in the category of their gender, age and weight';

-- The category is read from the athlete and the tournament, rows of other tables, which a CHECK never reads: a trigger with the function.
CREATE TRIGGER TournamentEntries_category_fits
    BEFORE INSERT OR UPDATE ON TournamentEntries
    FOR EACH ROW
    WHEN (NEW.Category.Id IS DISTINCT FROM
          WeightCategoryOf(NEW.Athlete.Gender, NEW.Athlete.BirthDate, NEW.Athlete.WeightKg, NEW.Tournament.StartsOn))
    SIGNAL SQLSTATE '45004' SET MESSAGE_TEXT = 'The athlete does not fit that category on the day of the tournament';

CREATE TABLE Referees (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    FirstName TEXT NOT NULL,
    LastName TEXT COLLATE es_ES NOT NULL,
    Country ITEM REFERENCES Countries NOT NULL,
    Grade TEXT NOT NULL,
    CHECK (Grade IN ('regional', 'national', 'continental', 'international'))
);
COMMENT ON TABLE Referees IS 'The referees of the tournaments';

CREATE TABLE Bouts (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Tournament ITEM REFERENCES Tournaments NOT NULL,
    Category ITEM REFERENCES WeightCategories NOT NULL,
    Stage TEXT NOT NULL,
    White ITEM REFERENCES TournamentEntries NOT NULL,
    Blue ITEM REFERENCES TournamentEntries NOT NULL,
    Winner ITEM REFERENCES TournamentEntries NOT NULL,
    Referee ITEM REFERENCES Referees NOT NULL,
    Score TEXT NOT NULL,
    DurationSeconds NUMBER:0 NOT NULL,
    GoldenScore BOOLEAN NOT NULL DEFAULT FALSE,
    CHECK (Stage IN ('pool', 'round-of-16', 'quarter-final', 'semi-final', 'repechage', 'bronze', 'final')),
    CHECK (Score IN ('ippon', 'waza-ari', 'hansoku-make', 'decision')),
    CHECK (DurationSeconds > 0)
);
COMMENT ON TABLE Bouts IS 'The bouts of each tournament, white against blue, and who won';

CREATE TRIGGER Bouts_two_judokas_and_one_winner
    BEFORE INSERT OR UPDATE ON Bouts
    FOR EACH ROW
    WHEN (NEW.White.Id = NEW.Blue.Id OR (NEW.Winner.Id <> NEW.White.Id AND NEW.Winner.Id <> NEW.Blue.Id))
    SIGNAL SQLSTATE '45005' SET MESSAGE_TEXT = 'A bout is between two different judokas, and one of them wins';

CREATE TABLE Sponsorships (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Tournament ITEM REFERENCES Tournaments NOT NULL,
    Products ARRAY REFERENCES Products,
    Amount NUMBER:2 NOT NULL,
    CHECK (Amount > 0)
);
COMMENT ON TABLE Sponsorships IS 'What the company gives to a tournament it sponsors: money and products';

-- Customer service

CREATE TABLE TicketMessages (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    FromCustomer BOOLEAN NOT NULL,
    Body TEXT NOT NULL,
    SentAt TIMESTAMP NOT NULL
);
COMMENT ON TABLE TicketMessages IS 'A message of a support ticket, owned by its ticket';

CREATE TABLE SupportTickets (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Customer ITEM REFERENCES Customers NOT NULL,
    SalesOrder ITEM REFERENCES Orders,
    Subject TEXT NOT NULL,
    Body TEXT NOT NULL,
    Status TEXT NOT NULL DEFAULT 'open',
    Priority NUMBER:0 NOT NULL,
    AssignedTo ITEM REFERENCES Employees,
    Messages ARRAY REFERENCES TicketMessages ON DELETE CASCADE,
    CreatedAt TIMESTAMP NOT NULL,
    ClosedAt TIMESTAMP,
    CHECK (Status IN ('open', 'waiting', 'closed')),
    CHECK (Priority BETWEEN 1 AND 4),
    CHECK (ClosedAt IS NULL OR ClosedAt >= CreatedAt)
);
COMMENT ON TABLE SupportTickets IS 'The questions and complaints of the customers, in English, with their messages inside';
CREATE FULLTEXT INDEX SupportTickets_text ON SupportTickets (Subject, Body) LANGUAGE en;

-- The system

CREATE TABLE AuditLog (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    TableName TEXT NOT NULL,
    RowKey TEXT NOT NULL,
    Operation TEXT NOT NULL,
    ChangedAt TIMESTAMP NOT NULL,
    Details JSON,
    CHECK (Operation IN ('insert', 'update', 'delete'))
);
COMMENT ON TABLE AuditLog IS 'The trace that the audit triggers leave';

CREATE TABLE WebSessions (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Account ITEM REFERENCES Accounts NOT NULL,
    Token GUID NOT NULL UNIQUE,
    StartedAt TIMESTAMP NOT NULL,
    LastUsedAt TIMESTAMP NOT NULL,
    UserAgent TEXT
);
COMMENT ON TABLE WebSessions IS 'The open sessions of the web shop';

CREATE TABLE AccessLog (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    Account ITEM REFERENCES Accounts,
    RequestPath TEXT NOT NULL,
    IpAddress TEXT NOT NULL,
    StatusCode NUMBER:0 NOT NULL,
    VisitedAt TIMESTAMP NOT NULL INDEXED,
    CHECK (StatusCode BETWEEN 100 AND 599)
);
COMMENT ON TABLE AccessLog IS 'The requests to the web shop';

CREATE TABLE Settings (
    Name TEXT PRIMARY KEY,
    Content JSON NOT NULL
);
COMMENT ON TABLE Settings IS 'The settings of the web shop, one JSON value each';

-- Functions, procedures and views

CREATE FUNCTION PriceWithTax(@Amount NUMBER:2, @CountryCode TEXT) RETURNS NUMBER:2
    READS SQL DATA
    RETURN ROUND(@Amount * (100 + (SELECT VatPercent FROM Countries WHERE Code = @CountryCode)) / 100, 2);

CREATE FUNCTION TopSellingProducts(@From DATE, @To DATE)
    RETURNS TABLE (Sku TEXT, Name TEXT, Units NUMBER:0, Sales NUMBER:2)
    READS SQL DATA
    RETURN SELECT p.Sku, p.Name, SUM(l.Quantity), SUM(l.LineTotal)
           FROM Orders o
           CROSS JOIN UNNEST(o.Lines) AS l
           JOIN Products p ON l.Variant.Id = ANY(p.Variants.Id)
           WHERE o.PlacedAt >= @From AND o.PlacedAt < @To + INTERVAL '1' DAY AND o.Status <> 'cancelled'
           GROUP BY p.Sku, p.Name
           ORDER BY SUM(l.Quantity) DESC
           LIMIT 10;

CREATE PROCEDURE RequestReturn(IN @OrderNumber NUMBER:0, IN @LineId NUMBER:0, IN @Reason TEXT, IN @ExchangeSku TEXT, OUT @ReturnId NUMBER:0)
BEGIN ATOMIC
    DECLARE @OrderId NUMBER:0;
    DECLARE @Status TEXT;
    DECLARE @ExchangeVariantId NUMBER:0;
    DECLARE EXIT HANDLER FOR NOT FOUND
        SIGNAL SQLSTATE '45010' SET MESSAGE_TEXT = 'There is no order with that number';
    SELECT Id, Status INTO @OrderId, @Status FROM Orders WHERE OrderNumber = @OrderNumber;
    IF @Status <> 'delivered' THEN
        SIGNAL SQLSTATE '45011' SET MESSAGE_TEXT = 'Only a delivered order can be returned';
    END IF;
    IF NOT EXISTS (SELECT 1 FROM Orders WHERE Id = @OrderId AND @LineId = ANY(Lines.Id)) THEN
        SIGNAL SQLSTATE '45012' SET MESSAGE_TEXT = 'That line is not of that order';
    END IF;
    IF @ExchangeSku IS NOT NULL THEN
        SET @ExchangeVariantId = (SELECT Id FROM ProductVariants WHERE Sku = @ExchangeSku);
        IF @ExchangeVariantId IS NULL THEN
            SIGNAL SQLSTATE '45013' SET MESSAGE_TEXT = 'There is no variant with that Sku';
        END IF;
    END IF;
    INSERT INTO OrderReturns (SalesOrder, Line, Reason, ExchangeVariant, RequestedAt)
    VALUES (@OrderId, @LineId, @Reason, @ExchangeVariantId, CURRENT_TIMESTAMP);
    SET @ReturnId = (SELECT Id FROM OrderReturns WHERE Line = @LineId);
END;

CREATE VIEW CustomerOrderSummary AS
    SELECT c.Id AS Customer, c.FirstName, c.LastName, COUNT(o.Id) AS Orders, COALESCE(SUM(o.Total), 0) AS Total
    FROM Customers c
    LEFT JOIN Orders o ON o.Customer = c.Id AND o.Status <> 'cancelled'
    GROUP BY c.Id, c.FirstName, c.LastName;
COMMENT ON VIEW CustomerOrderSummary IS 'Each customer with the count and the total of their orders';

CREATE VIEW ClubMembers AS
    SELECT k.Id AS Club, k.Name, COUNT(m.Id) AS Members,
           SUM(CASE WHEN m.Belt = 'black' THEN 1 ELSE 0 END) AS BlackBelts,
           SUM(CASE WHEN m.Belt IN ('brown', 'blue') THEN 1 ELSE 0 END) AS BrownAndBlueBelts
    FROM Clubs k
    LEFT JOIN Customers m ON m.Club = k.Id
    GROUP BY k.Id, k.Name;
COMMENT ON VIEW ClubMembers IS 'Each club with its members and their belts';
