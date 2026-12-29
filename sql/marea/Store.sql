-- DrUalcman Enterprises, AmbesaSQL® Marea: what Store adds to the tables of Remanso (sql/remanso/Store.sql), which it runs first.
-- Marea does the work between Store and Warehouse with events (MODEL.md, section 5). The events go here, before the data, so that the links of
-- Warehouse find them when its automation runs; nothing sends them until the triggers of Store.Automation.sql exist.

-- A new order, with one row for each of its lines, for Warehouse to reserve the stock
CREATE EVENT OrderPlaced (@id NUMBER:0) AS
SELECT o.OrderNumber, o.PlacedAt, l.Variant.Sku AS Sku, l.Quantity
FROM Orders o CROSS JOIN UNNEST(o.Lines) AS l
WHERE o.Id = @id;

-- A line that the customer sends back, for Warehouse to expect it; in an exchange of size, the variant that goes back instead
CREATE EVENT ReturnRequested (@id NUMBER:0) AS
SELECT r.SalesOrder.OrderNumber AS OrderNumber, l.Variant.Sku AS Sku, l.Quantity, r.Reason, x.Sku AS ExchangeSku, r.RequestedAt
FROM OrderReturns r
JOIN OrderLines l ON l.Id = r.Line.Id
LEFT JOIN ProductVariants x ON x.Id = r.ExchangeVariant.Id
WHERE r.Id = @id;

-- A new variant of the catalogue, with the name and the weight of its product, for Warehouse to keep it as an item
CREATE EVENT VariantAdded (@id NUMBER:0) AS
SELECT v.Sku,
       COALESCE((SELECT p.Name || ' ' || v.SizeCode || ' ' || v.Color FROM Products p WHERE v.Id = ANY(p.Variants.Id)), v.Sku) AS Name,
       COALESCE((SELECT CAST(p.Details.weightGrams AS NUMBER:0) FROM Products p WHERE v.Id = ANY(p.Variants.Id)), 500) AS WeightGrams
FROM ProductVariants v
WHERE v.Id = @id;

-- The archive of the access log, which its TTL fills (Store.Automation.sql): the same columns as AccessLog, with Id not numbered, because it comes
-- from AccessLog. Created here, before the data, so that it carries its comment and the TTL does not create it.
CREATE TABLE AccessLogArchive (
    Id NUMBER:0 PRIMARY KEY,
    Account ITEM REFERENCES Accounts,
    RequestPath TEXT NOT NULL,
    IpAddress TEXT NOT NULL,
    StatusCode NUMBER:0 NOT NULL,
    VisitedAt TIMESTAMP NOT NULL INDEXED
);
COMMENT ON TABLE AccessLogArchive IS 'The requests to the web shop older than 90 days, moved here by the TTL of AccessLog';
