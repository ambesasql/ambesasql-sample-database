-- PASSWORD: the engine keeps only the PBKDF2 hash of each password, and PASSWORD_MATCHES checks one.
-- The passwords of the sample are published: judo-<Id> (judo-1, judo-2...). A real application passes them as parameters.
SELECT Id, Email, AccountType
FROM Accounts
WHERE Id = 3 AND PASSWORD_MATCHES(Secret, 'judo-3', 'PBKDF2');

SELECT COUNT(*) AS MatchingAccounts
FROM Accounts
WHERE Id = 3 AND PASSWORD_MATCHES(Secret, 'judo-4', 'PBKDF2');