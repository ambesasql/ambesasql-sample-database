-- DrUalcman Enterprises, AmbesaSQL® Marea: the work of Store with Warehouse, now with events and row expiry, after the history is loaded.
-- It runs after sql/remanso/Store.Automation.sql and takes away what events and TTL replace (MODEL.md, section 5); the monthly closing stays.

DROP JOB TakeStock;
DROP TABLE StockTakenUpTo;
DROP JOB SyncItems;
DROP JOB SendSurveys;
DROP JOB AnswerBackInStock;
DROP JOB CleanOldSessions;

-- What Store sends to Warehouse
CREATE TRIGGER Orders_send_placed
    AFTER INSERT ON Orders
    FOR EACH ROW
    SEND EVENT OrderPlaced (NEW.Id);

CREATE TRIGGER Returns_send_requested
    AFTER INSERT ON OrderReturns
    FOR EACH ROW
    SEND EVENT ReturnRequested (NEW.Id);

CREATE TRIGGER ProductVariants_send_added
    AFTER INSERT ON ProductVariants
    FOR EACH ROW
    SEND EVENT VariantAdded (NEW.Id);

-- What Store does with what Warehouse sends: a shipped order changes its status and its survey opens
CREATE EVENT LINK MarkShipped
FROM DATABASE Warehouse EVENT OrderShipped
AS BEGIN
    DECLARE @OrderNumber NUMBER:0;
    SET @OrderNumber = JSON_VALUE(@data, '$[0].orderNumber');
    UPDATE Orders SET Status = 'shipped' WHERE OrderNumber = @OrderNumber AND Status IN ('placed', 'paid');
    INSERT INTO Surveys (SalesOrder, SentAt)
    SELECT o.Id, CURRENT_TIMESTAMP FROM Orders o
    WHERE o.OrderNumber = @OrderNumber AND NOT EXISTS (SELECT 1 FROM Surveys v WHERE v.SalesOrder = o.Id);
END;

-- Stock that came back answers the alerts of its variant, and the shop's application, listening to back_in_stock, writes to the customers
CREATE EVENT LINK AnswerBackInStock
FROM DATABASE Warehouse EVENT StockReceived
AS BEGIN
    DECLARE @Sku TEXT;
    SET @Sku = JSON_VALUE(@data, '$[0].sku');
    UPDATE BackInStockAlerts a
    JOIN ProductVariants v ON a.Variant = v.Id
    SET a.NotifiedAt = CURRENT_TIMESTAMP
    WHERE a.NotifiedAt IS NULL AND v.Sku = @Sku;
    NOTIFY back_in_stock, @Sku;
END;

-- Row expiry instead of the job CleanOldSessions, last of all: the first pass of each TTL runs at once, and a long one would keep the
-- statements after it waiting. Old sessions and carts go, and a place in a tournament that was not paid in 48 hours too
ALTER TABLE WebSessions SET TTL ON LastUsedAt FOR INTERVAL '30' DAY;
ALTER TABLE Carts SET TTL ON LastUsedAt FOR INTERVAL '60' DAY;
ALTER TABLE TournamentReservations SET TTL ON ReservedAt FOR INTERVAL '48' HOUR;

-- The access log is not deleted but moved: after 90 days each request goes to AccessLogArchive (Store.sql)
ALTER TABLE AccessLog SET TTL ON VisitedAt FOR INTERVAL '90' DAY TO AccessLogArchive;
