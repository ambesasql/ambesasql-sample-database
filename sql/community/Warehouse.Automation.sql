-- DrUalcman Enterprises: what reacts to the new writes of the warehouse (Warehouse), from AmbesaSQL® Community.
-- Created after the history is loaded, like Store.Automation.sql.

-- Notification when an item falls below its minimum in a warehouse
CREATE TRIGGER Stock_low
    AFTER UPDATE OF Quantity ON Stock
    FOR EACH ROW
    WHEN (NEW.Quantity < NEW.MinimumQuantity AND OLD.Quantity >= OLD.MinimumQuantity)
    NOTIFY low_stock, NEW.StockItem.Sku || ' in ' || NEW.Warehouse.Code;

-- Change tracking: what changed in the stock since a version
ALTER TABLE Stock ENABLE CHANGE_TRACKING WITH (CHANGE_RETENTION = 30 DAYS);
