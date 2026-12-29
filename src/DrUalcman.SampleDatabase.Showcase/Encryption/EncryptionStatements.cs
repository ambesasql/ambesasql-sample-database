using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Encryption;

public static class EncryptionStatements
{
    public const string PASSWORD_PARAMETER = "@password";
    public const int ROWS_READ = 10;
    public const string PAYROLLS = "Payrolls";
    public const string BANK_ACCOUNTS = "BankAccounts";
    public const string MEDICAL_CHECKS = "MedicalChecks";
    public const string PAYMENT_CARDS = "PaymentCards";

    public static ShownStatement OpenKey(string databaseName)
    {
        ShownStatement statement = new ShownStatement($"Give the password of {databaseName} to this session, as a parameter: it is never written in the SQL",
            OpenKeyLine(databaseName));
        return statement;
    }

    public static string OpenKeyLine(string databaseName)
    {
        string openKeyLine = $"ALTER DATABASE {databaseName} OPEN KEY {PASSWORD_PARAMETER};";
        return openKeyLine;
    }

    public static bool UsesThePassword(ShownStatement statement)
    {
        bool usesThePassword = statement.Sql.Contains(PASSWORD_PARAMETER, StringComparison.Ordinal);
        return usesThePassword;
    }

    public static ShownStatement EncryptedTables(string storeDatabase, bool givesThePassword)
    {
        string query = "SELECT TABLE_NAME, ROW_COUNT, TABLE_COMMENT FROM INFORMATION_SCHEMA.TABLES" + Environment.NewLine +
            $"WHERE TABLE_CATALOG = {SqlTextLiteral.Quote(storeDatabase)} AND ENCRYPTED = 'YES' ORDER BY TABLE_NAME;";
        ShownStatement statement = givesThePassword
            ? new ShownStatement($"The encrypted tables of {storeDatabase}, with their rows counted once the session has given the password",
                OpenKeyLine(storeDatabase) + Environment.NewLine + query)
            : new ShownStatement($"The encrypted tables of {storeDatabase}: without the password, ROW_COUNT is NULL", query);
        return statement;
    }

    public static ShownStatement ReadTable(string storeDatabase, string tableName, bool givesThePassword)
    {
        string query = QueryOf(tableName);
        string sql = givesThePassword
            ? OpenKeyLine(storeDatabase) + Environment.NewLine + ActivityStatements.InDatabase(storeDatabase, query)
            : ActivityStatements.InDatabase(storeDatabase, query);
        string whatItDoes = givesThePassword
            ? $"{WhatTheReadShows(tableName)}, with the password given to the session"
            : $"{WhatTheReadShows(tableName)}, without the password";
        ShownStatement statement = new ShownStatement(whatItDoes, sql);
        return statement;
    }

    private static string WhatTheReadShows(string tableName)
    {
        string whatItShows = tableName switch
        {
            PAYROLLS => "The ten biggest payrolls of the last month, with the employee and the department",
            BANK_ACCOUNTS => "Ten bank accounts where the employees are paid, with the employee",
            MEDICAL_CHECKS => "The last ten athletes who were not fit for a tournament",
            PAYMENT_CARDS => "The ten cards of the customers that expire first",
            _ => $"Ten rows of {tableName}"
        };
        return whatItShows;
    }

    private static string QueryOf(string tableName)
    {
        string query = tableName switch
        {
            PAYROLLS =>
                "SELECT e.FirstName, e.LastName, d.Name AS Department, p.PayMonth, p.Gross, p.Net, p.TaxWithheld" + Environment.NewLine +
                "FROM Payrolls p" + Environment.NewLine +
                "JOIN Employees e ON e.Id = p.Employee.Id" + Environment.NewLine +
                "JOIN Departments d ON d.Id = e.Department.Id" + Environment.NewLine +
                "WHERE p.PayMonth = (SELECT MAX(PayMonth) FROM Payrolls)" + Environment.NewLine +
                $"ORDER BY p.Gross DESC FETCH FIRST {ROWS_READ} ROWS ONLY;",
            BANK_ACCOUNTS =>
                "SELECT e.FirstName, e.LastName, b.Holder, b.Iban" + Environment.NewLine +
                "FROM BankAccounts b" + Environment.NewLine +
                "JOIN Employees e ON e.Id = b.Employee.Id" + Environment.NewLine +
                $"ORDER BY e.LastName, e.FirstName FETCH FIRST {ROWS_READ} ROWS ONLY;",
            MEDICAL_CHECKS =>
                "SELECT c.FirstName, c.LastName, t.Name AS Tournament, m.CheckedOn, m.Notes" + Environment.NewLine +
                "FROM MedicalChecks m" + Environment.NewLine +
                "JOIN Customers c ON c.Id = m.Athlete.Id" + Environment.NewLine +
                "JOIN Tournaments t ON t.Id = m.Tournament.Id" + Environment.NewLine +
                "WHERE NOT m.Fit" + Environment.NewLine +
                $"ORDER BY m.CheckedOn DESC FETCH FIRST {ROWS_READ} ROWS ONLY;",
            PAYMENT_CARDS =>
                "SELECT c.FirstName, c.LastName, p.LastDigits, p.ExpiresOn" + Environment.NewLine +
                "FROM PaymentCards p" + Environment.NewLine +
                "JOIN Customers c ON c.Id = p.Customer.Id" + Environment.NewLine +
                $"ORDER BY p.ExpiresOn FETCH FIRST {ROWS_READ} ROWS ONLY;",
            _ => $"SELECT * FROM {tableName} FETCH FIRST {ROWS_READ} ROWS ONLY;"
        };
        return query;
    }
}
