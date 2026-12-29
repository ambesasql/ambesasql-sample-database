-- LISTEN EVENT: an application receives the data of each event, as it is sent, without a link. In the console ambesasql, one session listens:
USE Store;
LISTEN EVENT OrderPlaced;
-- and another one places an order (INSERT INTO Orders {...}); the first one receives OrderPlaced with the JSON rows of the event.
-- The alerts of stock that came back arrive with NOTIFY, from the link AnswerBackInStock:
LISTEN back_in_stock;
UNLISTEN EVENT OrderPlaced;
UNLISTEN back_in_stock;
