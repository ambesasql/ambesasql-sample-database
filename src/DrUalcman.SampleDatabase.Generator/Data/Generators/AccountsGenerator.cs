using DrUalcman.SampleDatabase.Generator.Schema;

namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>
/// The accounts of the web shop, of some customers and of the staff. Their password is published on the site: judo-&lt;Id&gt; (judo-1,
/// judo-2...), never a real one; the engine keeps only its PBKDF2 hash, and each one takes about a quarter of a second to write.
/// </summary>
public static class AccountsGenerator
{
    public const string PASSWORD_PREFIX = "judo-";
    private const int ADMINISTRATOR_COUNT = 2;
    private const int ROWS_PER_TRANSACTION_OF_HASHED_PASSWORDS = 200;

    public static void Generate(SampleGenerationContext context)
    {
        SampleRandom random = context.Random;
        GeneratedTable accountsTable = context.DataSet.AddTable("Accounts", SchemaPart.Store,
            "Id", "Email", "Secret", "AccountType", "Customer", "Employee", "LastSignInAt");
        accountsTable.RowsPerTransaction = ROWS_PER_TRANSACTION_OF_HASHED_PASSWORDS;
        foreach (GeneratedPerson customer in random.SeveralOf(context.Customers, context.Volumes.CustomerAccounts))
        {
            string accountType = customer.ClubId is not null && random.Chance(0.1) ? "club" : "customer";
            AddAccount(context, accountsTable, customer.Email, accountType, customer.Id, employeeId: null);
        }
        foreach (GeneratedPerson employee in context.Employees.Take(context.Volumes.StaffAccounts))
        {
            string accountType = employee.Id <= ADMINISTRATOR_COUNT ? "admin" : "staff";
            AddAccount(context, accountsTable, employee.Email, accountType, customerId: null, employee.Id);
        }
    }

    private static void AddAccount(SampleGenerationContext context, GeneratedTable accountsTable, string email, string accountType, int? customerId, int? employeeId)
    {
        SampleRandom random = context.Random;
        int accountId = accountsTable.NextId;
        DateTimeOffset? lastSignInAt = random.Chance(0.8)
            ? SampleCalendar.InstantIn("Europe/Madrid", random.DateBetween(SampleCalendar.LastDay.AddDays(-120), SampleCalendar.LastDay), random.TimeBetween(7, 23))
            : null;
        accountsTable.AddRow(
            SqlLiteral.Integer(accountId),
            SqlLiteral.Text(email),
            SqlLiteral.Text(PASSWORD_PREFIX + accountId),
            SqlLiteral.Text(accountType),
            SqlLiteral.OptionalInteger(customerId),
            SqlLiteral.OptionalInteger(employeeId),
            SqlLiteral.OptionalTimestamp(lastSignInAt));
        context.Accounts.Add(new GeneratedAccount(accountId, accountType, customerId, employeeId));
    }
}
