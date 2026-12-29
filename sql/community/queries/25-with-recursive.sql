-- WITH and WITH RECURSIVE: the tree of the catalogue, and the chain of managers of an employee.
WITH RECURSIVE Tree AS (
    SELECT Id, Name, CAST(Name AS TEXT) AS Path, 0 AS Depth FROM Categories WHERE Parent IS NULL
    UNION ALL
    SELECT c.Id, c.Name, t.Path || ' > ' || c.Name, t.Depth + 1 FROM Categories c JOIN Tree t ON c.Parent = t.Id
)
SELECT Path, Depth FROM Tree ORDER BY Path;

WITH RECURSIVE Chain AS (
    SELECT Id, FirstName, LastName, Manager.Id AS ManagerId, 0 AS Level FROM Employees WHERE Id = 20
    UNION ALL
    SELECT e.Id, e.FirstName, e.LastName, e.Manager.Id, c.Level + 1 FROM Employees e JOIN Chain c ON e.Id = c.ManagerId
)
SELECT Level, FirstName, LastName FROM Chain ORDER BY Level;