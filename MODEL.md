# The model of the AmbesaSQL® sample database

The design of the sample database of **DrUalcman Enterprises**: the company, every table with its database and the edition it starts in, the other
objects, and which feature of AmbesaSQL® each one shows, with a query for each. The schema itself is written in `sql/<edition>/<database>.sql` by
the generator (`src/`); this document is what it follows.

## 1. The company

DrUalcman Enterprises sells judo equipment from Valencia since 2019. It sells online across Europe, in its own shops in several cities and to clubs,
which buy for their members and fit out whole dojos with tatamis. Its catalogue has white and blue judogis in every size and weight of fabric, belts of
every grade, training wear, tatamis and mats for clubs and for home, protections, and the equipment of the referees: uniforms, scoreboards, timers and
control tables. It also organises and sponsors tournaments, with entries by gender, age group and weight category, and keeps their bouts.

The customers, clubs, employees, referees, products and suppliers are invented; the cities, their coordinates and their time zones are real. No real
athlete, club, federation or brand appears anywhere: a product is approved for competition, never approved by somebody.

## 2. Conventions

- **Relations, never loose keys.** A table points to another with `ITEM REFERENCES` (one row) or `ARRAY REFERENCES` (a list it owns, with
  `ON DELETE CASCADE`), never with a numeric column that holds a key.
- **Between two databases, the business key.** A relation lives inside one database, so where the paid editions split the company in `Store` and
  `Warehouse`, the two sides meet by a value people use anyway: the `Sku` of a product variant and the `OrderNumber` of an order. Community has the same
  columns, so that the schema of `Warehouse` is the same in every edition.
- **Names**: tables in plural and PascalCase, keys `Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY`, no column named with a reserved word (`SalesOrder`,
  not `Order`; `OrderNumber`, `DeliveryZone` and `StockItem`, because `Number`, `Zone` and `Item` are reserved too). Every table has its `COMMENT ON TABLE`.
- **Money** is `NUMBER:2` in euros; **instants** are `TIMESTAMP` with their offset, in the time zone of the database, `Europe/Madrid`; **days** are
  `DATE`.

## 3. The tables

`S` is the table in `Store` and `W` in `Warehouse` in the paid editions; in Community every table is in the one database, `DrUalcman`. The edition is the
first one that has the table; each edition has every table of the one before.

(*) A `CHECK` cannot read the key of a relation (`Customer IS NULL`, `White <> Blue`), not even of a foreign key written as in the standard, so
these rules are triggers `BEFORE INSERT OR UPDATE` with `SIGNAL` until the engine allows it.

### 3.1. People, clubs and places

| Table | Db | From | Columns that matter and relations | Constraints | Shows |
|---|---|---|---|---|---|
| `Countries` | S | Community | `Code TEXT PRIMARY KEY` (ISO 3166, in lower case: a `TEXT` key is the name of its file), `Name`, `VatPercent NUMBER:1` | `CHECK (LENGTH(Code) = 2)`; `CHECK (VatPercent BETWEEN 0 AND 30)` | A natural text key; the VAT that `PriceWithTax` adds |
| `Cities` | S | Community | `Country ITEM REFERENCES Countries`, `Name`, `Location GEOGRAPHY:POINT`, `TimeZone` | `UNIQUE (Country, Name)` | Points, `CREATE SPATIAL INDEX`, real time zones |
| `Addresses` | S | Community | `Street`, `PostalCode`, `City ITEM REFERENCES Cities`, `Location GEOGRAPHY:POINT` | | A record owned by whoever points to it |
| `Clubs` | S | Community | `Name`, `City`, `Address ITEM REFERENCES Addresses ON DELETE CASCADE`, `Location`, `DojoAreaSquareMeters NUMBER:1`, `FoundedOn DATE` | `CHECK (DojoAreaSquareMeters > 0)` | Distance from a club to a shop |
| `Customers` | S | Community | `FirstName`, `LastName TEXT COLLATE es_ES`, `Email`, `Phone`, `BirthDate DATE:dd/MM/yyyy`, `Gender`, `Belt`, `Dan`, `WeightKg NUMBER:1`, `Club ITEM REFERENCES Clubs ON DELETE SET NULL`, `Address ITEM REFERENCES Addresses ON DELETE CASCADE`, `Preferences JSON`, `Tags TEXT ARRAY`, `CreatedAt TIMESTAMP` | `Email UNIQUE`; `CHECK (Belt IN ('white', 'yellow', 'orange', 'green', 'blue', 'brown', 'black'))`; `CHECK (Dan IS NULL OR (Belt = 'black' AND Dan BETWEEN 1 AND 10))`; `CHECK (Gender IN ('F', 'M'))` | A date with its own mask, a collation, JSON, a list, one `INSERT` with the address inside |
| `Accounts` | S | Community | `Email`, `Secret PASSWORD:PBKDF2`, `AccountType`, `Customer ITEM REFERENCES Customers`, `Employee ITEM REFERENCES Employees`, `LastSignInAt` | `UNIQUE INDEX ((LOWER(Email)))`; `CHECK (AccountType IN ('customer', 'club', 'staff', 'admin'))`; one of `Customer` and `Employee`, by a trigger (*) | `PASSWORD` and `PASSWORD_MATCHES` |

### 3.2. The catalogue

| Table | Db | From | Columns that matter and relations | Constraints | Shows |
|---|---|---|---|---|---|
| `Categories` | S | Community | `Name`, `Slug`, `Parent ITEM REFERENCES Categories` | `Slug UNIQUE` | A tree read with `WITH RECURSIVE` |
| `Products` | S | Community | `Sku`, `Name`, `Description`, `Category ITEM REFERENCES Categories`, `Price NUMBER:2`, `Details JSON`, `Tags TEXT ARRAY`, `Similarity VECTOR:16`, `Discontinued BOOLEAN DEFAULT FALSE`, `Variants ARRAY REFERENCES ProductVariants ON DELETE CASCADE`, `Photos ARRAY REFERENCES ProductPhotos ON DELETE CASCADE`, `CreatedAt` | `Sku UNIQUE`; `CHECK (Price >= 0)`; `CHECK (Details IS JSON OBJECT)` | Full text in English, a JSON path index (`Details.material`, in every product), similar products with `VECTOR_DISTANCE`, change tracking |
| `ProductVariants` | S | Community | `Sku`, `SizeCode`, `Color`, `ExtraPrice NUMBER:2 DEFAULT 0`, `Barcode` | `Sku UNIQUE`; `Barcode UNIQUE`; `CHECK (REGEXP_LIKE(Barcode, '^[0-9]{13}$'))`; `CHECK (Color IN ('white', 'yellow', 'orange', 'green', 'blue', 'brown', 'black', 'red', 'grey'))`, every colour of a belt | Children owned by a list |
| `ProductPhotos` | S | Community | `Photo BLOB`, `Caption`, `SortOrder` | | `BLOB` |
| `PriceHistory` | S | Community | `Product ITEM REFERENCES Products`, `OldPrice`, `NewPrice`, `ChangedAt` | | Filled by a trigger (price audit) |
| `Reviews` | S | Community | `Product ITEM REFERENCES Products`, `Customer ITEM REFERENCES Customers`, `Rating`, `Title`, `Body`, `Flagged BOOLEAN DEFAULT FALSE`, `CreatedAt` | `CHECK (Rating BETWEEN 1 AND 5)`; `UNIQUE (Product, Customer)` | Full text in Spanish, `NOTIFY review_flagged`, a materialized view always up to date |
| `Promotions` | S | Community | `Code`, `DiscountPercent`, `ValidFrom`, `ValidTo`, `Products ARRAY REFERENCES Products` | `Code UNIQUE`; `CHECK (DiscountPercent BETWEEN 1 AND 70)`; `CHECK (ValidFrom < ValidTo)` | A list that points to rows it does not own |

### 3.3. Shops and sales

| Table | Db | From | Columns that matter and relations | Constraints | Shows |
|---|---|---|---|---|---|
| `Shops` | S | Community | `Name`, `City ITEM REFERENCES Cities`, `Address ITEM REFERENCES Addresses ON DELETE CASCADE`, `Location`, `OpensAt TIME:HH:mm`, `ClosesAt TIME:HH:mm`, `OpeningDays TEXT ARRAY` | `CHECK (OpensAt < ClosesAt)` | `TIME`, the nearest shop, local time with `AT TIME ZONE` |
| `DeliveryZones` | S | Community | `Name`, `Area GEOGRAPHY:POLYGON`, `ShippingCost NUMBER:2`, `DeliveryDays NUMBER:0` | `CHECK (DeliveryDays BETWEEN 1 AND 15)` | `ST_Contains`, `ST_Area` |
| `Carts` | S | Community | `Account ITEM REFERENCES Accounts`, `CreatedAt`, `LastUsedAt`, `Lines ARRAY REFERENCES CartLines ON DELETE CASCADE` | | Cleaned by a job (Remanso) and by `TTL` (Marea) |
| `CartLines` | S | Community | `Variant ITEM REFERENCES ProductVariants`, `Quantity` | `CHECK (Quantity > 0)` | |
| `Orders` | S | Community | `OrderNumber NUMBER:0 DEFAULT NEXT VALUE FOR OrderNumbers`, `PublicId GUID DEFAULT GEN_RANDOM_UUID()`, `Customer ITEM REFERENCES Customers NOT NULL`, `Club ITEM REFERENCES Clubs`, `Channel`, `Shop ITEM REFERENCES Shops`, `Status`, `PlacedAt`, `ShippingAddress ITEM REFERENCES Addresses`, `DeliveryZone ITEM REFERENCES DeliveryZones`, `ShippingCost`, `Promotion ITEM REFERENCES Promotions`, `Payment JSON`, `Lines ARRAY REFERENCES OrderLines ON DELETE CASCADE`, `Subtotal GENERATED ALWAYS AS (SUM(Lines.LineTotal)) STORED`, `Total GENERATED ALWAYS AS (SUM(Lines.LineTotal) + ShippingCost) STORED` | `OrderNumber UNIQUE`; `CHECK (COUNT(Lines.Id) >= 1)`; `CHECK (Channel IN ('online', 'shop', 'club'))`; a shop for the channel `shop`, by a trigger (*); `CHECK (Status IN ('placed', 'paid', 'shipped', 'delivered', 'cancelled', 'returned'))` | A sequence without gaps, a whole order in one `INSERT`, totals and checks over the children, `NOTIFY order_placed`, partial index |
| `OrderLines` | S | Community | `Variant ITEM REFERENCES ProductVariants NOT NULL`, `Quantity`, `UnitPrice`, `DiscountPercent NUMBER:0 DEFAULT 0`, `LineTotal GENERATED ALWAYS AS (ROUND(Quantity * UnitPrice * (100 - DiscountPercent) / 100, 2)) STORED` | `CHECK (Quantity > 0)` | Generated columns; a trigger takes the stock |
| `Invoices` | S | Community | `InvoiceNumber NUMBER:0 DEFAULT NEXT VALUE FOR InvoiceNumbers`, `SalesOrder ITEM REFERENCES Orders`, `Club ITEM REFERENCES Clubs`, `IssuedAt`, `TaxRate NUMBER:2`, `TaxAmount`, `Total` | `UNIQUE (SalesOrder)` | A second sequence; invoices only for clubs and on request |
| `OrderReturns` | S | Community | `SalesOrder ITEM REFERENCES Orders`, `Line ITEM REFERENCES OrderLines`, `Reason`, `ExchangeVariant ITEM REFERENCES ProductVariants`, `Status`, `RequestedAt`, `ResolvedAt` | `CHECK (Reason IN ('size', 'defect', 'changed-mind'))`; `CHECK (Status IN ('requested', 'received', 'refunded', 'exchanged', 'rejected'))`; `UNIQUE (Line)`; an exchange only for the size, by a trigger (*) | A trigger that only lets the status move forwards (`SIGNAL`) |
| `BackInStockAlerts` | S | Community | `Customer ITEM REFERENCES Customers`, `Variant ITEM REFERENCES ProductVariants`, `CreatedAt`, `NotifiedAt` | `UNIQUE (Customer, Variant)` | Answered by a job (Remanso) and by an event (Marea) |
| `Surveys` | S | Community | `SalesOrder ITEM REFERENCES Orders`, `SentAt`, `AnsweredAt`, `Score`, `Remarks` | `UNIQUE (SalesOrder)`; `CHECK (Score BETWEEN 0 AND 10)` | Opened when an order is shipped (an event from Marea) |

### 3.4. Tournaments

| Table | Db | From | Columns that matter and relations | Constraints | Shows |
|---|---|---|---|---|---|
| `Venues` | S | Community | `Name`, `City ITEM REFERENCES Cities`, `Location`, `Capacity`, `Mats` | `CHECK (Mats BETWEEN 1 AND 12)` | |
| `WeightCategories` | S | Community | `Code`, `Gender`, `AgeGroup`, `MinKg NUMBER:1`, `MaxKg NUMBER:1` | `Code UNIQUE`; `CHECK (AgeGroup IN ('U15', 'U18', 'U21', 'Senior', 'Veteran'))`; `CHECK (MaxKg IS NULL OR MinKg < MaxKg)` | A function that finds the category of an athlete |
| `Tournaments` | S | Community | `Name`, `Venue ITEM REFERENCES Venues`, `StartsOn DATE`, `EndsOn DATE`, `Tier`, `EntryFee`, `Categories ARRAY REFERENCES WeightCategories`, `Sponsored BOOLEAN` | `CHECK (StartsOn <= EndsOn)`; `CHECK (Tier IN ('club', 'regional', 'national', 'international'))` | |
| `TournamentReservations` | S | Community | `Tournament ITEM REFERENCES Tournaments`, `Athlete ITEM REFERENCES Customers`, `Category ITEM REFERENCES WeightCategories`, `ReservedAt` | `UNIQUE (Tournament, Athlete)` | A place held until it is paid: `TTL` of 48 hours (Marea) |
| `TournamentEntries` | S | Community | `Tournament`, `Athlete ITEM REFERENCES Customers`, `Category`, `Club ITEM REFERENCES Clubs`, `Fee`, `EnteredAt` | `UNIQUE (Tournament, Athlete)`; the athlete fits the category on the day of the tournament, by a trigger with `WeightCategoryOf` (a `CHECK` never reads another row) | Sent to `Headquarters` (Pleamar) |
| `Referees` | S | Community | `FirstName`, `LastName`, `Country ITEM REFERENCES Countries`, `Grade` | `CHECK (Grade IN ('regional', 'national', 'continental', 'international'))` | |
| `Bouts` | S | Community | `Tournament`, `Category`, `Stage`, `White ITEM REFERENCES TournamentEntries`, `Blue ITEM REFERENCES TournamentEntries`, `Winner ITEM REFERENCES TournamentEntries`, `Referee ITEM REFERENCES Referees`, `Score`, `DurationSeconds`, `GoldenScore BOOLEAN` | the winner is one of the two and the two are different, by a trigger (*); `CHECK (Score IN ('ippon', 'waza-ari', 'hansoku-make', 'decision'))` | Window functions: medals and rankings |
| `Sponsorships` | S | Community | `Tournament`, `Products ARRAY REFERENCES Products`, `Amount` | `CHECK (Amount > 0)` | |

### 3.5. Staff and customer service

| Table | Db | From | Columns that matter and relations | Constraints | Shows |
|---|---|---|---|---|---|
| `Departments` | S | Community | `Name` | `Name UNIQUE` | |
| `Employees` | S | Community | `FirstName`, `LastName`, `Email`, `Department ITEM REFERENCES Departments`, `Shop ITEM REFERENCES Shops`, `Manager ITEM REFERENCES Employees`, `HiredOn DATE` | `Email UNIQUE` | The chain of managers with `WITH RECURSIVE` |
| `SupportTickets` | S | Community | `Customer`, `SalesOrder ITEM REFERENCES Orders`, `Subject`, `Body`, `Status`, `Priority`, `AssignedTo ITEM REFERENCES Employees`, `Messages ARRAY REFERENCES TicketMessages ON DELETE CASCADE`, `CreatedAt`, `ClosedAt` | `CHECK (Priority BETWEEN 1 AND 4)`; `CHECK (ClosedAt IS NULL OR ClosedAt >= CreatedAt)` | Full text in English |
| `TicketMessages` | S | Community | `FromCustomer BOOLEAN`, `Body`, `SentAt` | | |

### 3.6. The warehouse

| Table | Db | From | Columns that matter and relations | Constraints | Shows |
|---|---|---|---|---|---|
| `Items` | W | Community | `Sku`, `Name`, `WeightGrams` | `Sku UNIQUE` | The warehouse's own list of variants, kept by a trigger (Community), a job (Remanso) and an event (Marea) |
| `Warehouses` | W | Community | `Code`, `Name`, `City TEXT`, `CountryCode`, `Location GEOGRAPHY:POINT` | `Code UNIQUE` | |
| `Stock` | W | Community | `StockItem ITEM REFERENCES Items`, `Warehouse ITEM REFERENCES Warehouses`, `Quantity`, `MinimumQuantity` | `UNIQUE (StockItem, Warehouse)`; `CHECK (Quantity >= 0)` | `NOTIFY low_stock`, `MERGE`, change tracking |
| `StockMovements` | W | Community | `Stock ITEM REFERENCES Stock`, `Quantity`, `Reason`, `Reference`, `MovedAt` | `CHECK (Reason IN ('purchase', 'return', 'adjustment', 'transfer'))`; `CHECK (Quantity <> 0)` | Sales are not movements: they are the order lines |
| `Suppliers` | W | Community | `Name`, `CountryCode`, `Contact JSON` | `CHECK (LENGTH(CountryCode) = 2)` | |
| `PurchaseOrders` | W | Community | `PurchaseOrderNumber NUMBER:0 DEFAULT NEXT VALUE FOR PurchaseOrderNumbers`, `Supplier`, `Warehouse`, `Status`, `OrderedAt`, `ExpectedOn DATE`, `ReceivedAt`, `Lines ARRAY REFERENCES PurchaseOrderLines ON DELETE CASCADE`, `Total GENERATED ... STORED` | `PurchaseOrderNumber UNIQUE`; `CHECK (COUNT(Lines.Id) >= 1)` | |
| `PurchaseOrderLines` | W | Community | `StockItem ITEM REFERENCES Items`, `Quantity`, `UnitCost`, `LineTotal GENERATED ... STORED` | `CHECK (Quantity > 0)` | |
| `Shipments` | W | Community | `OrderNumber NUMBER:0`, `Warehouse`, `Carrier`, `TrackingNumber`, `ShippedAt`, `DeliveredAt`, `Destination GEOGRAPHY:POINT` | `TrackingNumber UNIQUE`; `CHECK (DeliveredAt IS NULL OR DeliveredAt >= ShippedAt)`; `CHECK (Carrier IN ('Rapidex', 'EuroParcel', 'Mensajeros del Turia'))` | The order by its business key |
| `StockReservations` | W | Marea | `OrderNumber`, `StockItem`, `Quantity`, `ReservedAt`, `Released BOOLEAN` | `CHECK (Quantity > 0)` | Written by the link of `OrderPlaced` |
| `ReturnReceipts` | W | Marea | `OrderNumber`, `StockItem`, `Quantity`, `ExpectedAt`, `ReceivedAt` | | Written by the link of `ReturnRequested` |

### 3.7. The system

| Table | Db | From | Columns that matter and relations | Constraints | Shows |
|---|---|---|---|---|---|
| `AuditLog` | S | Community | `TableName`, `RowKey`, `Operation`, `ChangedAt`, `Details JSON` | `CHECK (Operation IN ('insert', 'update', 'delete'))` | Triggers that leave a trace |
| `WebSessions` | S | Community | `Account ITEM REFERENCES Accounts`, `Token GUID`, `StartedAt`, `LastUsedAt`, `UserAgent` | `Token UNIQUE` | Cleaned by a job (Remanso) and by `TTL` (Marea) |
| `AccessLog` | S | Community | `Account ITEM REFERENCES Accounts`, `RequestPath`, `IpAddress`, `StatusCode`, `VisitedAt` | `CHECK (StatusCode BETWEEN 100 AND 599)` | `TTL ... TO AccessLogArchive` (Marea) |
| `Settings` | S | Community | `Name TEXT PRIMARY KEY`, `Content JSON` | | `INSERT ... ON CONFLICT` |
| `MonthlyClosings` | S | Remanso | `ClosingMonth DATE`, `Sales`, `Orders`, `StockValue`, `Purchases`, `ClosedAt` | `ClosingMonth UNIQUE` | A procedure that reads `Warehouse` with `database.table`, run by a job |
| `StockTakenUpTo` | S | Remanso | `LastOrder`, `TakenAt` | One row | The last order whose units the job `TakeStock` took from `Warehouse.Stock` (dropped in Marea) |
| `AccessLogArchive` | S | Marea | the columns of `AccessLog`, `Id` not numbered | | Created in `sql/marea/Store.sql`, with its comment, and filled by `TTL ... TO` |
| `Payrolls` | S | Pleamar | `Employee ITEM REFERENCES Employees`, `PayMonth DATE`, `Gross`, `Net`, `TaxWithheld` | `UNIQUE (Employee, PayMonth)` | `ENCRYPTED` |
| `BankAccounts` | S | Pleamar | `Employee ITEM REFERENCES Employees`, `Iban`, `Holder` | `CHECK (REGEXP_LIKE(Iban, '^[A-Z]{2}[0-9]{2}[A-Z0-9]{10,30}$'))` | `ENCRYPTED` |
| `MedicalChecks` | S | Pleamar | `Athlete ITEM REFERENCES Customers`, `Tournament ITEM REFERENCES Tournaments`, `CheckedOn DATE`, `Fit BOOLEAN`, `Notes` | `UNIQUE (Athlete, Tournament)` | `ENCRYPTED`: the medical check before a tournament |
| `PaymentCards` | S | Pleamar | `Customer ITEM REFERENCES Customers`, `Token`, `LastDigits`, `ExpiresOn DATE` | `CHECK (REGEXP_LIKE(LastDigits, '^[0-9]{4}$'))` | `ENCRYPTED`: the card behind the `Payment` of an order |

`Headquarters`, in Pleamar only, on a second server:

| Table | Columns that matter | Shows |
|---|---|---|
| `DailySales` | `SalesDay DATE`, `Shop TEXT`, `Channel`, `Orders`, `Sales` | Received from `Store` by a link from another server |
| `TournamentEntrySummaries` | `TournamentName`, `Category`, `Entries`, `Clubs` | Received from `Store` by a link from another server |

## 4. The other objects

The triggers that react to new writes, the materialized views and change tracking are in `sql/<edition>/<part>.Automation.sql`, which the generator runs after loading the history: the history is already what they would have written (the price changes, the audit trace, the stock), so loading it fires none of them, and from then on every write does. The rules on the keys of a row and `Customers_normalize` are in the schema itself, so the history is checked by them as it goes in.

| Object | Kind | Db | From | What it does |
|---|---|---|---|---|
| `OrderNumbers`, `InvoiceNumbers` | Sequence | S | Community | Numbers without gaps for orders and invoices |
| `PurchaseOrderNumbers` | Sequence | W | Community | Numbers of the purchase orders |
| `CustomerOrderSummary` | View | S | Community | Each customer with the count and the total of their orders |
| `ClubMembers` | View | S | Community | Each club with its members and their belts |
| `MonthlySales` | Materialized view | S | Community | Sales per month and channel, refreshed by hand (Community) and by a job (Remanso) |
| `ProductRatings` | Materialized view, `REFRESH IMMEDIATE` | S | Community | Average rating and number of reviews per product, always up to date |
| `AgeGroupOf(@BirthDate, @OnDay)` | Function | S | Community | The age group of an athlete on a day, counted by years; deterministic |
| `WeightCategoryOf(@Gender, @BirthDate, @WeightKg, @OnDay)` | Function | S | Community | The weight category of an athlete on a day |
| `PriceWithTax(@Amount, @CountryCode)` | Function | S | Community | The price with the VAT of the country |
| `TopSellingProducts(@From, @To)` | Table function | S | Community | The best-selling products between two dates |
| `RequestReturn(@OrderNumber, @LineId, @Reason, @ExchangeSku, OUT @ReturnId)` | Procedure | S | Community | Opens a return with its checks and handlers |
| `ReplenishStock(@WarehouseCode, OUT @PurchaseOrders)` | Procedure | W | Community | A purchase order for each item below its minimum, to its last supplier, with `FOR ... DO` |
| `CloseMonth(@ClosingMonth)` | Procedure | S | Remanso | The monthly closing, reading `Warehouse.Stock` and `Warehouse.PurchaseOrders` |
| `Products_audit_price` | Trigger | S | Community | `AFTER UPDATE OF Price`: a row in `PriceHistory` |
| `Customers_normalize` | Trigger | S | Community | `BEFORE INSERT OR UPDATE`: e-mail in lower case, names trimmed |
| `ProductVariants_item` | Trigger | S | Community | `AFTER INSERT`: the variant in `Items` (in Community; a job in Remanso and the event `VariantAdded` from Marea) |
| `OrderLines_take_stock` | Trigger | S | Community | `AFTER INSERT`: takes the stock of the main warehouse (in Community; in Remanso the job `TakeStock`, because a trigger only reaches its own database; Marea reserves it through `OrderPlaced`) |
| `Orders_placed` | Trigger | S | Community | `NOTIFY order_placed` with the order number |
| `Reviews_flagged` | Trigger | S | Community | `NOTIFY review_flagged` when a review is flagged |
| `Stock_low` | Trigger | W | Community | `NOTIFY low_stock` when the quantity falls below the minimum |
| `Returns_forward_only` | Trigger | S | Community | `BEFORE UPDATE OF Status`: `SIGNAL` on a step back, `ResolvedAt` when it ends |
| `Orders_audit_cancel`, `Accounts_audit_type` | Triggers | S | Community | A row in `AuditLog` |
| `NightlyBackup`, `SundayFullBackup` | Jobs | S, W | Remanso | `BACKUP ... INCREMENTAL` every night and a full one on Sundays |
| `RefreshMonthlySales` | Job | S | Remanso | Not yet: a job cannot run `REFRESH MATERIALIZED VIEW` (pending 11ej of the engine), so `MonthlySales` is refreshed by hand in every edition |
| `MonthlyClosing` | Job | S | Remanso | `CALL CloseMonth` on the first day of each month |
| `TakeStock` | Job | S | Remanso | Every five minutes, the units of the new orders taken from `Warehouse.Stock` of VLC, up to what there is (replaced by `OrderPlaced` in Marea) |
| `MorningReplenishment` | Job | W | Remanso | `CALL ReplenishStock` every morning |
| `CleanOldSessions` | Job | S | Remanso | `DELETE` of old sessions, carts and reservations (replaced by `TTL` in Marea) |
| `SyncItems`, `AnswerBackInStock` | Jobs | W, S | Remanso | The new variants into `Items`, and the alerts of stock that came back, with `database.table` |
| `OrderPlaced`, `ReturnRequested`, `VariantAdded` | Events | S | Marea | To `Warehouse`: reserve the stock, expect the return, add the item |
| `OrderShipped`, `StockReceived` | Events | W | Marea | To `Store`: the order is shipped and its survey opens; the alert of stock that came back, with `NOTIFY` |
| `DailySalesClosed`, `EntryConfirmed` | Events | S | Pleamar | To `Headquarters`, on another server |
| Indexes | | S, W | Community | `INDEXED` and `UNIQUE` columns; `Orders (Customer.Id, PlacedAt) INCLUDE (Total)`; `Orders (Status) WHERE Status = 'placed'`; `Accounts ((LOWER(Email)))`; `Products ((Details.material))`; full text on `Products` (`en`), `Reviews` (`es`) and `SupportTickets` (`en`); `VECTOR INDEX` on `Products (Similarity)`; `SPATIAL INDEX` on the points and the zones |

## 5. The databases of each edition

Each edition has exactly the databases it needs: one in Community and **exactly two**, `Store` and `Warehouse`, in the paid editions, so that they fit
in the trials of Marea and Pleamar, which give two. Pleamar adds `Headquarters`, alone on a second server. Every database is created with
`LOCALE 'es-ES' TIME ZONE 'Europe/Madrid'`; `Store` of Pleamar also has the `PASSWORD` of its encrypted tables.

The tables counted as the license counts them: the tables, the tables that a `TTL ... TO` creates and the event queues (one with events, two with
events and links); never views, materialized views, jobs, sequences or routines.

| Edition | Database | Tables | Queues | Counted | Limit | What it adds |
|---|---|---|---|---|---|---|
| AmbesaSQL® Community | `DrUalcman` | 47 | — | **47** | 60 (13 free for whoever tries it) | Every table of section 3 marked Community, in one database; the stock is taken by a trigger and `Items` kept by another |
| AmbesaSQL® Remanso | `Store` | 41 | — | 41 | 180 | The Community tables of `S`, `MonthlyClosings` and `StockTakenUpTo` |
| | `Warehouse` | 8 | — | 8 | 180 | The Community tables of `W` |
| AmbesaSQL® Marea | `Store` | 41 | 2 | 43 | none | `AccessLogArchive` (the archive of `TTL ... TO`) |
| | `Warehouse` | 10 | 2 | 12 | none | `StockReservations`, `ReturnReceipts` |
| AmbesaSQL® Pleamar | `Store` | 45 | 2 | 47 | none | `Payrolls`, `BankAccounts`, `MedicalChecks`, `PaymentCards`, `ENCRYPTED` |
| | `Warehouse` | 10 | 2 | 12 | none | Nothing new: the events never reach an encrypted table |
| | `Headquarters` (second server) | 2 | 1 or 2 | 3-4 | none | `DailySales`, `TournamentEntrySummaries` |

**How the work between the two databases changes** with the edition, which is what the site compares:

| Work | Community | Remanso | Marea | Pleamar |
|---|---|---|---|---|
| A new variant reaches `Items` | Trigger `ProductVariants_item` | Job `SyncItems` with `database.table` | Event `VariantAdded` | As Marea |
| A sale takes the stock | Trigger `OrderLines_take_stock` | Job `TakeStock`, writing `Warehouse.Stock` every five minutes | Event `OrderPlaced`, which reserves it in `StockReservations` | As Marea |
| A shipped order opens its survey | Inserted by the generator | Job `SendSurveys`, reading `Warehouse.Shipments` | Event `OrderShipped` | As Marea |
| Stock comes back for an alert | Query by hand | Job `AnswerBackInStock` | Event `StockReceived` and `NOTIFY` | As Marea |
| Old sessions, carts and reservations go | `DELETE` by hand | Job `CleanOldSessions` | `TTL` (and `TTL ... TO` for the access log) | As Marea |
| The monthly closing | Query by hand | Job `MonthlyClosing` | As Remanso | As Remanso |
| Headquarters learns the daily sales | — | — | — | Event `DailySalesClosed` from another server |

## 6. Every feature and where it is

The matrix of what AmbesaSQL® does (`08 SQL`) and the object that shows it. Each feature has its query in `sql/<edition>/queries/`; here, one line
each. The queries write literals where an application passes parameters, and roll back what they write, so that the copy stays as it is; the one
that shows an error says it in a comment (`-- The last statement fails with: ...`). A test restores the copy and runs every query without a warning.

| Feature | Object | From | Query |
|---|---|---|---|
| Native types (`NUMBER:d`, `TEXT`, `BOOLEAN`, `GUID`) | `Orders`, `Products` | Community | `01-native-types.sql`: `SELECT OrderNumber, PublicId, Channel, Total FROM Orders WHERE Total > 300` |
| Dates and times with a mask | `Customers.BirthDate DATE:dd/MM/yyyy`, `Shops.OpensAt TIME:HH:mm` | Community | `02-dates-with-a-mask.sql`: `SELECT FirstName, BirthDate FROM Customers WHERE BirthDate >= '2008-01-01'` |
| Time zones | the database (`Europe/Madrid`), `Shops`, `Cities.TimeZone` | Community | `03-time-zones.sql`: `SELECT s.Name, o.PlacedAt AT TIME ZONE c.TimeZone AS CityTime FROM Orders o JOIN Shops s ON o.Shop = s.Id JOIN Cities c ON s.City = c.Id` |
| `PASSWORD` | `Accounts.Secret` | Community | `04-password.sql`: `SELECT Id, Email FROM Accounts WHERE Id = 3 AND PASSWORD_MATCHES(Secret, 'judo-3', 'PBKDF2')` (an application passes them as parameters) |
| `JSON` and JSON paths | `Products.Details`, `Orders.Payment`, `Customers.Preferences` | Community | `05-json-paths.sql`: `SELECT Name, Details.weightGsm FROM Products WHERE Details.approvedForCompetition = TRUE` |
| Lists | `Products.Tags`, `Shops.OpeningDays` | Community | `06-lists.sql`: `SELECT Name FROM Products WHERE 'competition' = ANY (Tags)` |
| `BLOB` | `ProductPhotos.Photo` | Community | `07-blob.sql`: `SELECT Name, Photos FROM Products WHERE Sku = 'JG-COMP-750'` (each photo nested, its `Photo` in base64) |
| `VECTOR` | `Products.Similarity` | Community | `08-vector.sql`: the five products nearest to the competition judogi by `VECTOR_DISTANCE(Similarity, ..., COSINE)` |
| Geography | `Shops.Location`, `Clubs.Location`, `DeliveryZones.Area` | Community | `09-geography.sql`: `SELECT Name, ROUND(ST_Distance(Location, ST_Point(-0.3763, 39.4699)) / 1000) AS Km FROM Shops ORDER BY ...`, the zones that contain a point, the clubs near a shop |
| Relations `ITEM` and `ARRAY` | `Orders.Customer`, `Orders.Lines` | Community | `10-relations.sql`: `SELECT OrderNumber, Customer, Lines FROM Orders WHERE OrderNumber = 1043` (the customer and the lines come nested) |
| One `INSERT` per document | `Orders` with its lines | Community | `11-one-insert-per-document.sql`: `INSERT INTO Orders {"Customer": 5, "Channel": "online", ..., "Lines": [{"Variant": 12, "Quantity": 1, "UnitPrice": 89.90}, ...]} RETURNING ...` |
| `CHECK`, also over the children | `Customers.Belt`, `Orders` (`COUNT(Lines.Id) >= 1`), `Bouts` | Community | `12-check-constraints.sql`: an `INSERT` of an order without lines, which fails with its message |
| Generated columns | `OrderLines.LineTotal`, `Orders.Subtotal`, `Orders.Total` | Community | `13-generated-columns.sql`: `SELECT OrderNumber, Subtotal, ShippingCost, Total FROM Orders ORDER BY Total DESC FETCH FIRST 10 ROWS ONLY` |
| Sequences and identity | `OrderNumbers`, `InvoiceNumbers`, every `Id` | Community | `14-sequences-and-identity.sql`: `SELECT MIN(OrderNumber), MAX(OrderNumber), COUNT(*) FROM Orders` |
| Default values | `Products.Discontinued`, `Orders.OrderNumber`, `Orders.PublicId` | Community | `15-default-values.sql`: `INSERT INTO Products (Sku, Name, ...) VALUES (...) RETURNING Sku, Discontinued` |
| Collations | `Customers.LastName COLLATE es_ES` | Community | `16-collations.sql`: `SELECT DISTINCT LastName FROM Customers WHERE LastName >= 'Mu' ORDER BY LastName` (the `ñ` in its place) |
| Views | `CustomerOrderSummary`, `ClubMembers` | Community | `17-views.sql`: `SELECT * FROM CustomerOrderSummary ORDER BY Total DESC FETCH FIRST 10 ROWS ONLY` |
| Materialized views | `MonthlySales`, `ProductRatings` | Community | `18-materialized-views.sql`: `REFRESH MATERIALIZED VIEW MonthlySales`, and `ProductRatings` with `Reviews >= 3` |
| Triggers | `Products_audit_price`, `OrderLines_take_stock`, `Returns_forward_only`, `Customers_normalize` | Community | `19-triggers.sql`: `UPDATE Products SET Price = 94.90 WHERE Sku = 'JG-COMP-750'` and its row in `PriceHistory` |
| `NOTIFY` and `LISTEN` | `Orders_placed`, `Reviews_flagged`, `Stock_low` | Community | `20-notify-and-listen.sql`: `LISTEN order_placed` in the console `ambesasql`, and an order placed from another session |
| Functions and procedures | `WeightCategoryOf`, `PriceWithTax`, `TopSellingProducts`, `RequestReturn`, `ReplenishStock` | Community | `21-functions-and-procedures.sql`: `SELECT * FROM TopSellingProducts(DATE '2026-01-01', DATE '2026-06-30')`, the category of each black belt |
| Indexes (`INDEXED`, several columns, `INCLUDE`, partial, expression, JSON path) | see section 4 | Community | `22-indexes.sql`: `EXPLAIN SELECT PlacedAt, Total FROM Orders WHERE Customer.Id = 5` (the index with `INCLUDE`) and the others |
| Full text | `Products` (`en`), `Reviews` (`es`), `SupportTickets` (`en`) | Community | `23-full-text.sql`: `SELECT Title, CONTAINS_RANK((Title, Body), 'talla grande') AS Relevance FROM Reviews WHERE CONTAINS((Title, Body), 'talla grande -devolución') ORDER BY Relevance DESC` |
| `MERGE` and `ON CONFLICT` | `Stock` from the goods received, `Settings` | Community | `24-merge-and-on-conflict.sql`: `MERGE INTO Stock s USING (...) AS r ON ... WHEN MATCHED THEN UPDATE ... WHEN NOT MATCHED THEN INSERT ...` |
| `WITH` and `WITH RECURSIVE` | `Categories`, `Employees` | Community | `25-with-recursive.sql`: the tree of the catalogue and the chain of managers |
| Window functions | `Bouts`, `Orders` | Community | `26-window-functions.sql`: `RANK() OVER (ORDER BY COUNT(*) DESC)` of the clubs by bouts won, `ROW_NUMBER()` and `SUM() OVER` of a customer's orders |
| `JOIN`, `LATERAL`, `UNNEST`, `DISTINCT ON` | `Orders`, `Clubs` | Community | `27-join-lateral-unnest-distinct-on.sql`: `SELECT DISTINCT ON (Customer.Id) Customer.Id, OrderNumber, PlacedAt FROM Orders ORDER BY Customer.Id, PlacedAt DESC` (last order of each customer) |
| `UPDATE` and `DELETE` with `JOIN` | `Stock`, `Carts` | Community | `28-update-and-delete-with-join.sql`: `UPDATE Stock s JOIN Items i ON s.StockItem = i.Id SET s.MinimumQuantity = 10 WHERE i.Sku LIKE 'TAT-%'` |
| `RETURNING` | `Products`, `Orders` | Community | `29-returning.sql`: `UPDATE Products SET Price = ROUND(Price * 1.05, 2) WHERE Sku LIKE 'BT-%' RETURNING Sku, Name, Price` |
| Transactions | any order | Community | `30-transactions.sql`: `BEGIN`, two orders, `ROLLBACK` |
| Change tracking | `Products`, `Stock` | Community | `31-change-tracking.sql`: `SELECT p.Sku, c.SYS_CHANGE_OPERATION FROM CHANGETABLE(CHANGES Products, 0) AS c JOIN Products p ON p.Id = c.Id` |
| Temporary tables | the import of a price list | Community | `32-temporary-tables.sql`: `CREATE TEMPORARY TABLE PriceList (...)` and the `UPDATE ... JOIN` from it |
| `CREATE TABLE ... AS` | a copy of the orders of 2024 | Community | `33-create-table-as.sql`: `CREATE TABLE Orders2024 AS SELECT ... FROM Orders WHERE PlacedAt < '2025-01-01 00:00:00' WITH DATA` |
| `EXPLAIN` and `EXPLAIN ANALYZE` | any query | Community | `34-explain-analyze.sql`: `EXPLAIN ANALYZE SELECT OrderNumber, Total FROM Orders WHERE Status = 'placed'` |
| Catalog (`INFORMATION_SCHEMA`) and comments | every table | Community | `35-catalog-and-comments.sql`: `SELECT TABLE_NAME, TABLE_TYPE, TABLE_COMMENT FROM INFORMATION_SCHEMA.TABLES`, the relations and the database |
| Output names (`NAMES`) | any query | Community | `36-output-names.sql`: `SELECT OrderNumber, PlacedAt, ... FROM Orders WHERE OrderNumber = 1043 NAMES SNAKE_CASE_LOWER` |
| Backup and restore | the database | Community | `37-backup.sql`: `BACKUP DATABASE DrUalcman TO 'C:\Backups\DrUalcman-example-copy.zip'` (a full path), and `RESTORE DATABASE DrUalcman FROM '...'` after `DROP DATABASE` |
| Several databases and `database.table` | `Store`, `Warehouse` | Remanso | `SELECT i.Sku, s.Quantity FROM Warehouse.Stock s JOIN Warehouse.Items i ON s.StockItem = i.Id WHERE s.Quantity < s.MinimumQuantity` |
| Jobs | `NightlyBackup`, `MonthlyClosing`, `MorningReplenishment`... | Remanso | `SELECT * FROM INFORMATION_SCHEMA.JOBS` and its log |
| Row expiry (`TTL`, `TTL ... TO`) | `WebSessions`, `Carts`, `TournamentReservations`, `AccessLog` | Marea | `ALTER TABLE WebSessions SET TTL ON LastUsedAt FOR INTERVAL '30' DAY` |
| Events between databases | `OrderPlaced`, `OrderShipped`, `StockReceived`, `ReturnRequested`, `VariantAdded`; the trigger `Stock_send_received` is `NOT FOR EVENTS` | Marea | `SELECT * FROM INFORMATION_SCHEMA.EVENT_LOG ORDER BY 1 DESC FETCH FIRST 10 ROWS ONLY` |
| Encryption | `Payrolls`, `BankAccounts`, `MedicalChecks`, `PaymentCards` | Pleamar | `USE Store PASSWORD '...'` and `SELECT * FROM Payrolls WHERE PayMonth = DATE '2026-11-01'` |
| Events from another server | `DailySalesClosed`, `EntryConfirmed` to `Headquarters` | Pleamar | `CREATE EVENT LINK ... FROM 'store-server:7151' DATABASE Store EVENT DailySalesClosed PASSWORD '...' ALERT NOTIFY event_alerts AS ...` |

### What does not fit, and why

- **Users and permissions** (`GRANT`, roles): they belong to AmbesaSQL® Server or to the application, not to a database, and a database copy does not
  carry them. The import guide shows how to give access to the restored databases on the server.
- **Warnings**: a copy is built without a single `Warning:` (that is how it proves that everything in it works in its edition). The site shows a query
  that gives one, but it is not part of the data.
- **Connectors to other systems** (AmbesaSQL® Estuario): a separate product. The site mentions it next to the events.
- **A whole encrypted database** (`CREATE DATABASE ... ENCRYPTED PASSWORD`): Pleamar shows encryption by table, so that `Store` keeps its tables
  without personal data readable; the site shows the other form.
- **AmbesaSQL® Developer** has no copy of its own: it runs the copy of Marea and the encryption of Pleamar, embedded in one application.

## 7. The volumes

Three years of history, from January 2024 to December 2026, with the seasons of a judo shop: the peaks of **September and January**, when the courses
start, the weeks **before each tournament**, and a quiet August; each year sells about a quarter more than the one before. Each row is a file, so what
sets the volumes is not the 2 GB that Community leaves for the data, but how long a copy takes to restore: about 1.7 ms per file with the antivirus on.
The aim was **about 430,000 rows, restored in less than 10 minutes**; the copy of Community has 411,317 and restores in 11 to 12 minutes.

| Table | `full` | `small` |
|---|---|---|
| `Countries` | 30 | 30 |
| `Cities` | 180 | 180 |
| `Addresses` | 24,424 | 274 |
| `Clubs` | 400 | 10 |
| `Customers` | 24,000 | 240 |
| `Accounts` | 4,150 | 20 |
| `Categories` | 40 | 40 |
| `Products` | 608 | 64 |
| `ProductVariants` | 3,171 | 314 |
| `ProductPhotos` | 608 | 64 |
| `PriceHistory` | 2,500 | 25 |
| `Reviews` | 15,000 | 141 |
| `Promotions` | 60 | 6 |
| `Shops` | 24 | 24 |
| `DeliveryZones` | 60 | 60 |
| `Carts` and `CartLines` | 1,500 and 3,273 | 15 and 29 |
| `Orders` | 50,000 | 500 |
| `OrderLines` | 112,562 | 1,175 |
| `Invoices` | 7,902 | 73 |
| `OrderReturns` | 2,802 | 26 |
| `BackInStockAlerts` | 1,500 | 15 |
| `Surveys` | 12,209 | 139 |
| `Venues` | 40 | 5 |
| `WeightCategories` | 70 | 70 |
| `Tournaments` | 90 | 3 |
| `TournamentReservations` | 300 | 10 |
| `TournamentEntries` | 12,674 | 69 |
| `Referees` | 150 | 10 |
| `Bouts` | 10,034 | 33 |
| `Sponsorships` | 52 | 3 |
| `Departments` and `Employees` | 8 and 150 | 8 and 20 |
| `SupportTickets` and `TicketMessages` | 4,000 and 10,500 | 40 and 118 |
| `Items` | 3,171 | 314 |
| `Warehouses` | 3 | 3 |
| `Stock` | 9,513 | 942 |
| `StockMovements` | 15,000 | 150 |
| `Suppliers` | 25 | 5 |
| `PurchaseOrders` and `PurchaseOrderLines` | 900 and 9,111 | 9 and 78 |
| `Shipments` | 38,516 | 389 |
| `AuditLog` | 3,777 | 37 |
| `WebSessions` | 1,200 | 12 |
| `AccessLog` | 25,000 | 250 |
| `Settings` | 30 | 30 |
| **Total** | **411,317** | **6,072** |

- **110.1 MB** in Community (`SIZE_BYTES`, 412,986 files), far from the 2 GB; the copy, `DrUalcman-Community-DrUalcman.zip`, is 133 MB.
- **Building it** takes about 3 h 40 min: the rows about an hour (about 4 ms each; the accounts at about 230 ms each, `PBKDF2` with its 600,000
  iterations, which is the point of it, written 200 per transaction so that none reaches the five minutes after which the engine rolls it back),
  and the copy two and a half hours (about 22 ms per file with the antivirus on, pending 11ep of the engine).
- **A query that goes through the 50,000 orders** takes minutes the first time in each process (pending 11eq of the engine); the ones that go by an
  index, a key or a few rows take less than a second.
- **`small`** is the same model with about 1.5 % of the rows, the same reference tables (countries, cities, categories, shops, zones, weight
  categories) and only 20 accounts: it builds in about a minute, and the tests (which build it, restore its copy and run every example query) take
  about two.
- **The paid editions have the same rows**, split between `Store` and `Warehouse`: what changes from one edition to the next is what the engine does
  with them, not how many there are. Marea and Pleamar add a few hundred reservations and receipts made by their events; Pleamar adds 2,783 payrolls
  (the last two years), 150 bank accounts, 12,674 medical checks (one per tournament entry) and 4,000 payment cards, and `Headquarters` 9,793 daily
  sales (by day, shop and channel) and 2,640 summaries (by tournament and category).
