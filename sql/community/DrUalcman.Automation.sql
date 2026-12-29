-- DrUalcman Enterprises: the work between the shop and the warehouse in AmbesaSQL® Community, where both are in the one database.
-- The paid editions split them in Store and Warehouse and do this with a job (Remanso) or an event (Marea): MODEL.md, section 5.
-- Created after the history is loaded, like Store.Automation.sql.

-- A new variant becomes an item of the warehouse, with the name and the weight of its product
CREATE TRIGGER ProductVariants_item
    AFTER INSERT ON ProductVariants
    FOR EACH ROW
    INSERT INTO Items (Sku, Name, WeightGrams)
    VALUES (NEW.Sku,
            COALESCE((SELECT p.Name || ' ' || NEW.SizeCode || ' ' || NEW.Color FROM Products p WHERE NEW.Id = ANY(p.Variants.Id)), NEW.Sku),
            COALESCE((SELECT CAST(p.Details.weightGrams AS NUMBER:0) FROM Products p WHERE NEW.Id = ANY(p.Variants.Id)), 500));

-- A sale takes its units from the main warehouse, VLC: without enough stock, the order fails
CREATE TRIGGER OrderLines_take_stock
    AFTER INSERT ON OrderLines
    FOR EACH ROW
    UPDATE Stock SET Quantity = Quantity - NEW.Quantity
    WHERE Warehouse = (SELECT Id FROM Warehouses WHERE Code = 'VLC')
      AND StockItem = (SELECT Id FROM Items WHERE Sku = NEW.Variant.Sku);
