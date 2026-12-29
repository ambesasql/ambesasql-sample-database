-- DrUalcman Enterprises: what reacts to the new writes of the shop (Store), from AmbesaSQL® Community.
-- Created after the history is loaded: the history the generator writes is already what these would have written (the price changes, the
-- audit trace), and loading it fires none of them. From here on, every write fires them.

-- Price audit: one row in PriceHistory for each change of a price
CREATE TRIGGER Products_audit_price
    AFTER UPDATE OF Price ON Products
    FOR EACH ROW
    WHEN (OLD.Price <> NEW.Price)
    INSERT INTO PriceHistory (Product, OldPrice, NewPrice, ChangedAt)
    VALUES (NEW.Id, OLD.Price, NEW.Price, CURRENT_TIMESTAMP);

-- The status of a return only moves forwards, and a return that ends gets the moment it ended
CREATE TRIGGER Returns_forward_only
    BEFORE UPDATE OF Status ON OrderReturns
    FOR EACH ROW
    BEGIN ATOMIC
        IF OLD.Status IN ('refunded', 'exchanged', 'rejected') AND NEW.Status <> OLD.Status THEN
            SIGNAL SQLSTATE '45030' SET MESSAGE_TEXT = 'The return ' || OLD.Id || ' has already ended as ' || OLD.Status;
        END IF;
        IF OLD.Status = 'received' AND NEW.Status = 'requested' THEN
            SIGNAL SQLSTATE '45031' SET MESSAGE_TEXT = 'The return ' || OLD.Id || ' was already received';
        END IF;
        IF NEW.Status IN ('refunded', 'exchanged', 'rejected') AND OLD.Status NOT IN ('refunded', 'exchanged', 'rejected') THEN
            SET NEW.ResolvedAt = CURRENT_TIMESTAMP;
        END IF;
    END;

-- Notifications, for whoever listens (LISTEN order_placed in the console ambesasql)
CREATE TRIGGER Orders_placed
    AFTER INSERT ON Orders
    FOR EACH ROW
    NOTIFY order_placed, CAST(NEW.OrderNumber AS TEXT);

CREATE TRIGGER Reviews_flagged
    AFTER INSERT OR UPDATE OF Flagged ON Reviews
    FOR EACH ROW
    WHEN (NEW.Flagged = TRUE AND OLD.Flagged IS DISTINCT FROM TRUE)
    NOTIFY review_flagged, CAST(NEW.Id AS TEXT);

-- Audit trace
CREATE TRIGGER Orders_audit_cancel
    AFTER UPDATE OF Status ON Orders
    FOR EACH ROW
    WHEN (NEW.Status = 'cancelled' AND OLD.Status <> 'cancelled')
    INSERT INTO AuditLog (TableName, RowKey, Operation, ChangedAt, Details)
    VALUES ('Orders', CAST(NEW.OrderNumber AS TEXT), 'update', CURRENT_TIMESTAMP,
            JSON_OBJECT('field': 'Status', 'from': OLD.Status, 'to': NEW.Status));

CREATE TRIGGER Accounts_audit_type
    AFTER UPDATE OF AccountType ON Accounts
    FOR EACH ROW
    WHEN (NEW.AccountType <> OLD.AccountType)
    INSERT INTO AuditLog (TableName, RowKey, Operation, ChangedAt, Details)
    VALUES ('Accounts', CAST(NEW.Id AS TEXT), 'update', CURRENT_TIMESTAMP,
            JSON_OBJECT('field': 'AccountType', 'from': OLD.AccountType, 'to': NEW.AccountType));

-- Materialized views: one refreshed by hand, one always up to date
CREATE MATERIALIZED VIEW MonthlySales AS
    SELECT CAST(DATE_TRUNC('month', PlacedAt) AS DATE) AS SalesMonth, Channel, COUNT(*) AS Orders, SUM(Total) AS Sales
    FROM Orders
    WHERE Status <> 'cancelled'
    GROUP BY CAST(DATE_TRUNC('month', PlacedAt) AS DATE), Channel;
COMMENT ON MATERIALIZED VIEW MonthlySales IS 'Sales per month and channel, refreshed by hand with REFRESH MATERIALIZED VIEW MonthlySales';

CREATE MATERIALIZED VIEW ProductRatings REFRESH IMMEDIATE AS
    SELECT Product.Id AS Product, COUNT(*) AS Reviews, AVG(Rating) AS Average
    FROM Reviews
    GROUP BY Product.Id;
COMMENT ON MATERIALIZED VIEW ProductRatings IS 'The average rating and the number of reviews of each product, always up to date';

-- Change tracking: what changed in the catalogue since a version
ALTER TABLE Products ENABLE CHANGE_TRACKING WITH (CHANGE_RETENTION = 30 DAYS);
