-- DrUalcman Enterprises, AmbesaSQL® Remanso: what Store adds to the tables of Community (sql/community/Store.sql), which it runs first.
-- Remanso splits the model in two databases, Store and Warehouse, and does the work between them with jobs and database.table queries.

CREATE TABLE MonthlyClosings (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    ClosingMonth DATE NOT NULL UNIQUE,
    OrderCount NUMBER:0 NOT NULL,
    SalesTotal NUMBER:2 NOT NULL,
    ReturnCount NUMBER:0 NOT NULL,
    PurchaseOrderCount NUMBER:0 NOT NULL,
    PurchasesTotal NUMBER:2 NOT NULL,
    ShipmentCount NUMBER:0 NOT NULL,
    ClosedAt TIMESTAMP NOT NULL
);
COMMENT ON TABLE MonthlyClosings IS 'The closing of each month: the sales of Store and the purchases and shipments of Warehouse, written by the job MonthlyClosing';

CREATE TABLE StockTakenUpTo (
    Id NUMBER:0 AUTO_INCREMENT PRIMARY KEY,
    LastOrder NUMBER:0 NOT NULL,
    TakenAt TIMESTAMP NOT NULL
);
COMMENT ON TABLE StockTakenUpTo IS 'One row: the last order whose units the job TakeStock took from Warehouse, which a trigger cannot reach';
