using DrUalcman.SampleDatabase.Generator.Options;
using DrUalcman.SampleDatabase.Generator.Schema;

namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>
/// What only Pleamar has (MODEL.md, sections 5 and 7): the four encrypted tables of Store (the payrolls of the last two years, a bank account
/// per employee, a medical check per tournament entry, the cards of the customers who buy online) and the two tables of Headquarters, with
/// what the events DailySalesClosed and EntryConfirmed would have brought it from the history. It draws from its own seed, after every
/// other table, so the data of the other editions is the same with or without it.
/// </summary>
public static class PleamarDataGenerator
{
    private const int SEED_OFFSET = 7;
    private const int PAYROLL_MONTHS = 24;
    private const decimal SOCIAL_SECURITY_RATE = 0.0635m;

    private static readonly string[] MedicalNotesOfTheFit =
        ["Healthy", "Old knee injury, no pain", "Asthma under control", "Recovered from a shoulder sprain", "Wears glasses off the mat"];

    private static readonly string[] MedicalNotesOfTheUnfit =
        ["Fractured finger, six weeks off", "Concussion in the last month", "Torn knee ligament", "High blood pressure, to review"];

    public static void Generate(SampleGenerationContext context)
    {
        SampleRandom random = new SampleRandom(SampleRandom.SEED + SEED_OFFSET);
        GeneratePayrolls(context, random);
        GenerateBankAccounts(context, random);
        GenerateMedicalChecks(context, random);
        GeneratePaymentCards(context, random);
        GenerateDailySales(context);
        GenerateTournamentEntrySummaries(context);
    }

    private static void GeneratePayrolls(SampleGenerationContext context, SampleRandom random)
    {
        GeneratedTable payrollsTable = context.DataSet.AddEditionTable(SampleEdition.Pleamar, "Payrolls", SchemaPart.Store,
            "Id", "Employee", "PayMonth", "Gross", "Net", "TaxWithheld");
        DateOnly lastMonth = new DateOnly(SampleCalendar.LastDay.Year, SampleCalendar.LastDay.Month, 1);
        DateOnly firstMonth = lastMonth.AddMonths(1 - PAYROLL_MONTHS);
        foreach (GeneratedStaffMember staffMember in context.StaffMembers)
        {
            decimal monthlyGross = random.DecimalBetween(1400m, 4800m, 2);
            decimal taxRate = monthlyGross < 2000m ? 0.12m : monthlyGross < 3200m ? 0.17m : 0.22m;
            for (DateOnly payMonth = firstMonth; payMonth <= lastMonth; payMonth = payMonth.AddMonths(1))
            {
                if (staffMember.HiredOn < payMonth.AddMonths(1))
                {
                    decimal gross = payMonth.Year > firstMonth.Year ? Math.Round(monthlyGross * 1.03m, 2) : monthlyGross;
                    decimal taxWithheld = Math.Round(gross * taxRate, 2);
                    decimal net = gross - taxWithheld - Math.Round(gross * SOCIAL_SECURITY_RATE, 2);
                    payrollsTable.AddRow(SqlLiteral.Integer(payrollsTable.NextId), SqlLiteral.Integer(staffMember.Id), SqlLiteral.Date(payMonth),
                        SqlLiteral.Number(gross), SqlLiteral.Number(net), SqlLiteral.Number(taxWithheld));
                }
            }
        }
    }

    private static void GenerateBankAccounts(SampleGenerationContext context, SampleRandom random)
    {
        GeneratedTable bankAccountsTable = context.DataSet.AddEditionTable(SampleEdition.Pleamar, "BankAccounts", SchemaPart.Store,
            "Id", "Employee", "Iban", "Holder");
        HashSet<string> usedIbans = new HashSet<string>();
        foreach (GeneratedStaffMember staffMember in context.StaffMembers)
        {
            string iban = "ES" + random.Digits(22);
            while (!usedIbans.Add(iban))
            {
                iban = "ES" + random.Digits(22);
            }
            bankAccountsTable.AddRow(SqlLiteral.Integer(bankAccountsTable.NextId), SqlLiteral.Integer(staffMember.Id), SqlLiteral.Text(iban),
                SqlLiteral.Text(staffMember.FullName));
        }
    }

    private static void GenerateMedicalChecks(SampleGenerationContext context, SampleRandom random)
    {
        GeneratedTable medicalChecksTable = context.DataSet.AddEditionTable(SampleEdition.Pleamar, "MedicalChecks", SchemaPart.Store,
            "Id", "Athlete", "Tournament", "CheckedOn", "Fit", "Notes");
        foreach (GeneratedEntry entry in context.TournamentEntries)
        {
            DateOnly enteredOn = DateOnly.FromDateTime(entry.EnteredAt.DateTime);
            DateOnly dayBeforeTheTournament = entry.Tournament.StartsOn.AddDays(-1);
            DateOnly checkedOn = random.DateBetween(enteredOn < dayBeforeTheTournament ? enteredOn : dayBeforeTheTournament, dayBeforeTheTournament);
            bool fit = random.Chance(0.97);
            string? notes = fit
                ? random.Chance(0.3) ? random.Pick(MedicalNotesOfTheFit) : null
                : random.Pick(MedicalNotesOfTheUnfit);
            medicalChecksTable.AddRow(SqlLiteral.Integer(medicalChecksTable.NextId), SqlLiteral.Integer(entry.Athlete.Id),
                SqlLiteral.Integer(entry.Tournament.Id), SqlLiteral.Date(checkedOn), SqlLiteral.Boolean(fit), SqlLiteral.OptionalText(notes));
        }
    }

    private static void GeneratePaymentCards(SampleGenerationContext context, SampleRandom random)
    {
        GeneratedTable paymentCardsTable = context.DataSet.AddEditionTable(SampleEdition.Pleamar, "PaymentCards", SchemaPart.Store,
            "Id", "Customer", "Token", "LastDigits", "ExpiresOn");
        List<int> onlineCustomerIds = context.Orders
            .Where(order => order.Channel == "online")
            .Select(order => order.Customer.Id)
            .Distinct()
            .Take(context.Volumes.PaymentCards)
            .ToList();
        HashSet<string> usedTokens = new HashSet<string>();
        foreach (int customerId in onlineCustomerIds)
        {
            string token = NewCardToken(random);
            while (!usedTokens.Add(token))
            {
                token = NewCardToken(random);
            }
            DateOnly expiryMonth = new DateOnly(random.Between(2027, 2031), random.Between(1, 12), 1);
            paymentCardsTable.AddRow(SqlLiteral.Integer(paymentCardsTable.NextId), SqlLiteral.Integer(customerId), SqlLiteral.Text(token),
                SqlLiteral.Text(random.Digits(4)), SqlLiteral.Date(expiryMonth.AddMonths(1).AddDays(-1)));
        }
    }

    private static string NewCardToken(SampleRandom random)
    {
        string token = "tok_";
        for (int position = 0; position < 24; position++)
        {
            token += random.Chance(0.5) ? random.UpperCaseLetter().ToString() : random.Digits(1);
        }
        return token;
    }

    /// <summary>
    /// The sales of each day by shop and channel, as the event DailySalesClosed groups them (the orders not cancelled, by their day in Madrid,
    /// with Online for the orders without a shop), received at half past midnight of the next day, when the job CloseDailySales sends them.
    /// </summary>
    private static void GenerateDailySales(SampleGenerationContext context)
    {
        GeneratedTable dailySalesTable = context.DataSet.AddEditionTable(SampleEdition.Pleamar, "DailySales", SchemaPart.Headquarters,
            "Id", "SalesDay", "Shop", "Channel", "Orders", "Sales", "ReceivedAt");
        TimeZoneInfo madrid = TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid");
        IOrderedEnumerable<IGrouping<(DateOnly SalesDay, string Shop, string Channel), GeneratedOrder>> salesGroups = context.Orders
            .Where(order => order.Status != "cancelled")
            .GroupBy(order => (
                SalesDay: DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(order.PlacedAt, madrid).DateTime),
                Shop: order.Shop?.Name ?? "Online",
                Channel: order.Channel))
            .OrderBy(salesGroup => salesGroup.Key.SalesDay)
            .ThenBy(salesGroup => salesGroup.Key.Shop, StringComparer.Ordinal)
            .ThenBy(salesGroup => salesGroup.Key.Channel, StringComparer.Ordinal);
        foreach (IGrouping<(DateOnly SalesDay, string Shop, string Channel), GeneratedOrder> salesGroup in salesGroups)
        {
            DateTimeOffset receivedAt = SampleCalendar.InstantIn("Europe/Madrid", salesGroup.Key.SalesDay.AddDays(1), new TimeOnly(0, 30));
            dailySalesTable.AddRow(SqlLiteral.Integer(dailySalesTable.NextId), SqlLiteral.Date(salesGroup.Key.SalesDay),
                SqlLiteral.Text(salesGroup.Key.Shop), SqlLiteral.Text(salesGroup.Key.Channel), SqlLiteral.Integer(salesGroup.Count()),
                SqlLiteral.Number(salesGroup.Sum(order => order.Total)), SqlLiteral.Timestamp(receivedAt));
        }
    }

    /// <summary>How many athletes and clubs each category of each tournament has, as the event EntryConfirmed left it after the last entry.</summary>
    private static void GenerateTournamentEntrySummaries(SampleGenerationContext context)
    {
        GeneratedTable summariesTable = context.DataSet.AddEditionTable(SampleEdition.Pleamar, "TournamentEntrySummaries", SchemaPart.Headquarters,
            "Id", "TournamentName", "Category", "Entries", "Clubs", "UpdatedAt");
        foreach (IGrouping<(int TournamentId, string CategoryCode), GeneratedEntry> categoryEntries in context.TournamentEntries
                     .GroupBy(entry => (TournamentId: entry.Tournament.Id, entry.CategoryCode))
                     .OrderBy(categoryEntries => categoryEntries.Key.TournamentId)
                     .ThenBy(categoryEntries => categoryEntries.Key.CategoryCode, StringComparer.Ordinal))
        {
            GeneratedEntry lastEntry = categoryEntries.MaxBy(entry => entry.EnteredAt)!;
            int clubCount = categoryEntries.Where(entry => entry.Athlete.ClubId is not null).Select(entry => entry.Athlete.ClubId).Distinct().Count();
            summariesTable.AddRow(SqlLiteral.Integer(summariesTable.NextId), SqlLiteral.Text(lastEntry.Tournament.Name),
                SqlLiteral.Text(categoryEntries.Key.CategoryCode), SqlLiteral.Integer(categoryEntries.Count()), SqlLiteral.Integer(clubCount),
                SqlLiteral.Timestamp(lastEntry.EnteredAt.AddSeconds(1)));
        }
    }
}
