using DrUalcman.SampleDatabase.Generator.Schema;

namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>
/// What comes after the orders: the invoices (every order of a club and some others, asked for), the returns, the surveys of the shipped
/// orders, the reviews of what was delivered, the alerts of stock that came back and the carts left behind.
/// </summary>
public static class AfterSalesGenerator
{
    private static readonly double[] RatingWeights = [0.06, 0.07, 0.12, 0.30, 0.45];
    private static readonly double[] SurveyScoreWeights = [0.01, 0.01, 0.01, 0.02, 0.03, 0.05, 0.08, 0.15, 0.22, 0.2, 0.22];

    public static DateTimeOffset LastInstant { get; } = SampleCalendar.InstantIn("Europe/Madrid", SampleCalendar.LastDay, new TimeOnly(23, 59, 0));

    public static void Generate(SampleGenerationContext context)
    {
        GenerateInvoices(context);
        GenerateReturns(context);
        GenerateSurveys(context);
        GenerateReviews(context);
        GenerateBackInStockAlerts(context);
        GenerateCarts(context);
    }

    private static void GenerateInvoices(SampleGenerationContext context)
    {
        SampleRandom random = context.Random;
        GeneratedTable invoicesTable = context.DataSet.AddTable("Invoices", SchemaPart.Store,
            "Id", "SalesOrder", "Club", "IssuedAt", "TaxRate", "TaxAmount", "Total");
        foreach (GeneratedOrder order in context.Orders.Where(order => order.Status != "cancelled" && order.Status != "placed"))
        {
            if (order.Channel == "club" || random.Chance(0.07))
            {
                string countryCode = order.DeliveryZone?.CountryCode ?? "ES";
                decimal taxRate = context.Reference.Country(countryCode).VatPercent;
                decimal taxAmount = Math.Round(order.Total * taxRate / 100, 2, MidpointRounding.AwayFromZero);
                invoicesTable.AddRow(
                    SqlLiteral.Integer(invoicesTable.NextId),
                    SqlLiteral.Integer(order.Id),
                    SqlLiteral.OptionalInteger(order.Channel == "club" ? order.Customer.ClubId : null),
                    SqlLiteral.Timestamp(order.PlacedAt.AddHours(2)),
                    SqlLiteral.Number(taxRate),
                    SqlLiteral.Number(taxAmount),
                    SqlLiteral.Number(order.Total + taxAmount));
            }
        }
    }

    private static void GenerateReturns(SampleGenerationContext context)
    {
        SampleRandom random = context.Random;
        Dictionary<int, List<GeneratedVariant>> variantsByProductId = context.Variants.GroupBy(variant => variant.Product.Id)
            .ToDictionary(group => group.Key, group => group.ToList());
        GeneratedTable returnsTable = context.DataSet.AddTable("OrderReturns", SchemaPart.Store,
            "Id", "SalesOrder", "Line", "Reason", "ExchangeVariant", "Status", "RequestedAt", "ResolvedAt");
        foreach (GeneratedOrder order in context.Orders.Where(order => order.HasReturn))
        {
            GeneratedOrderLine line = random.Pick(order.Lines);
            string reason = order.Status == "returned" ? random.Pick(["defect", "changed-mind"])
                : random.Pick(["size", "size", "size", "size", "size", "defect", "defect", "changed-mind", "changed-mind"]);
            GeneratedVariant? exchangeVariant = null;
            if (reason == "size" && random.Chance(0.7))
            {
                List<GeneratedVariant> otherSizes = variantsByProductId[line.Variant.Product.Id]
                    .Where(variant => variant.Color == line.Variant.Color && variant.SizeCode != line.Variant.SizeCode)
                    .ToList();
                exchangeVariant = otherSizes.Count == 0 ? null : random.Pick(otherSizes);
            }
            DateTimeOffset requestedAt = order.DeliveredAt!.Value.AddDays(random.Between(2, 20));
            DateTimeOffset resolvedAt = requestedAt.AddDays(random.Between(4, 12));
            string finalStatus = exchangeVariant is not null ? "exchanged" : reason == "defect" && random.Chance(0.2) ? "rejected" : "refunded";
            string status = order.Status == "returned" ? "refunded"
                : resolvedAt <= LastInstant ? finalStatus
                : requestedAt.AddDays(3) <= LastInstant ? "received"
                : "requested";
            if (order.Status == "returned" && resolvedAt > LastInstant)
            {
                requestedAt = order.DeliveredAt.Value.AddHours(30);
                resolvedAt = requestedAt.AddDays(2);
            }
            returnsTable.AddRow(
                SqlLiteral.Integer(returnsTable.NextId),
                SqlLiteral.Integer(order.Id),
                SqlLiteral.Integer(line.Id),
                SqlLiteral.Text(reason),
                SqlLiteral.OptionalInteger(exchangeVariant?.Id),
                SqlLiteral.Text(status),
                SqlLiteral.Timestamp(Earliest(requestedAt, LastInstant)),
                SqlLiteral.OptionalTimestamp(status == "refunded" || status == "exchanged" || status == "rejected" ? Earliest(resolvedAt, LastInstant) : null));
        }
    }

    private static void GenerateSurveys(SampleGenerationContext context)
    {
        SampleRandom random = context.Random;
        List<GeneratedOrder> shippedOrders = context.Orders.Where(order => order.IsShipped).ToList();
        double surveyChance = Math.Min(1, (double)context.Volumes.Surveys / Math.Max(1, shippedOrders.Count));
        GeneratedTable surveysTable = context.DataSet.AddTable("Surveys", SchemaPart.Store, "Id", "SalesOrder", "SentAt", "AnsweredAt", "Score", "Remarks");
        foreach (GeneratedOrder order in shippedOrders)
        {
            if (random.Chance(surveyChance))
            {
                DateTimeOffset answeredAt = order.ShippedAt.AddDays(random.Between(1, 10)).AddHours(random.Between(1, 9));
                bool answered = random.Chance(0.55) && answeredAt <= LastInstant;
                surveysTable.AddRow(
                    SqlLiteral.Integer(surveysTable.NextId),
                    SqlLiteral.Integer(order.Id),
                    SqlLiteral.Timestamp(order.ShippedAt),
                    SqlLiteral.OptionalTimestamp(answered ? answeredAt : null),
                    SqlLiteral.OptionalInteger(answered ? random.WeightedPosition(SurveyScoreWeights) : null),
                    SqlLiteral.OptionalText(answered && random.Chance(0.3) ? ReviewTexts.SurveyRemark(random) : null));
            }
        }
    }

    private static void GenerateReviews(SampleGenerationContext context)
    {
        SampleRandom random = context.Random;
        List<(GeneratedOrder Order, GeneratedOrderLine Line)> deliveredLines = context.Orders
            .Where(order => order.Status == "delivered" || order.Status == "returned")
            .SelectMany(order => order.Lines.Select(line => (order, line)))
            .ToList();
        double reviewChance = Math.Min(1, context.Volumes.Reviews * 1.15 / Math.Max(1, deliveredLines.Count));
        HashSet<(int ProductId, int CustomerId)> reviewed = new HashSet<(int ProductId, int CustomerId)>();
        GeneratedTable reviewsTable = context.DataSet.AddTable("Reviews", SchemaPart.Store,
            "Id", "Product", "Customer", "Rating", "Title", "Body", "Flagged", "CreatedAt");
        int linePosition = 0;
        while (linePosition < deliveredLines.Count && reviewsTable.Rows.Count < context.Volumes.Reviews)
        {
            (GeneratedOrder order, GeneratedOrderLine line) = deliveredLines[linePosition];
            DateTimeOffset createdAt = (order.DeliveredAt ?? order.PlacedAt).AddDays(random.Between(2, 30)).AddHours(random.Between(1, 10));
            if (random.Chance(reviewChance) && createdAt <= LastInstant && reviewed.Add((line.Variant.Product.Id, order.Customer.Id)))
            {
                int rating = random.WeightedPosition(RatingWeights) + 1;
                reviewsTable.AddRow(
                    SqlLiteral.Integer(reviewsTable.NextId),
                    SqlLiteral.Integer(line.Variant.Product.Id),
                    SqlLiteral.Integer(order.Customer.Id),
                    SqlLiteral.Integer(rating),
                    SqlLiteral.Text(ReviewTexts.TitleFor(rating, random)),
                    SqlLiteral.Text(ReviewTexts.BodyFor(rating, random)),
                    SqlLiteral.Boolean(random.Chance(0.01)),
                    SqlLiteral.Timestamp(createdAt));
            }
            linePosition++;
        }
    }

    private static void GenerateBackInStockAlerts(SampleGenerationContext context)
    {
        SampleRandom random = context.Random;
        HashSet<(int CustomerId, int VariantId)> alerted = new HashSet<(int CustomerId, int VariantId)>();
        GeneratedTable alertsTable = context.DataSet.AddTable("BackInStockAlerts", SchemaPart.Store, "Id", "Customer", "Variant", "CreatedAt", "NotifiedAt");
        while (alertsTable.Rows.Count < context.Volumes.BackInStockAlerts)
        {
            GeneratedCustomer customer = random.Pick(context.CustomerProfiles);
            GeneratedVariant variant = random.Pick(context.Variants);
            if (alerted.Add((customer.Id, variant.Id)))
            {
                DateTimeOffset createdAt = SampleCalendar.InstantIn("Europe/Madrid",
                    random.DateBetween(SalesSeasons.FirstSalesDay, SampleCalendar.LastDay), random.TimeBetween(8, 23));
                DateTimeOffset notifiedAt = createdAt.AddDays(random.Between(3, 40));
                alertsTable.AddRow(
                    SqlLiteral.Integer(alertsTable.NextId),
                    SqlLiteral.Integer(customer.Id),
                    SqlLiteral.Integer(variant.Id),
                    SqlLiteral.Timestamp(createdAt),
                    SqlLiteral.OptionalTimestamp(random.Chance(0.6) && notifiedAt <= LastInstant ? notifiedAt : null));
            }
        }
    }

    private static void GenerateCarts(SampleGenerationContext context)
    {
        SampleRandom random = context.Random;
        List<GeneratedAccount> shoppingAccounts = context.Accounts.Where(account => account.CustomerId is not null).ToList();
        GeneratedTable cartLinesTable = context.DataSet.AddTable("CartLines", SchemaPart.Store, "Id", "Variant", "Quantity");
        GeneratedTable cartsTable = context.DataSet.AddTable("Carts", SchemaPart.Store, "Id", "Account", "CreatedAt", "LastUsedAt", "Lines");
        for (int cartNumber = 0; cartNumber < context.Volumes.Carts; cartNumber++)
        {
            List<int> lineIds = new List<int>();
            foreach (GeneratedVariant variant in random.SeveralOf(context.Variants, random.Pick([1, 1, 2, 2, 3, 4])))
            {
                int lineId = cartLinesTable.NextId;
                cartLinesTable.AddRow(SqlLiteral.Integer(lineId), SqlLiteral.Integer(variant.Id), SqlLiteral.Integer(random.Pick([1, 1, 1, 2, 3])));
                lineIds.Add(lineId);
            }
            DateTimeOffset createdAt = SampleCalendar.InstantIn("Europe/Madrid",
                random.DateBetween(SampleCalendar.LastDay.AddDays(-90), SampleCalendar.LastDay), random.TimeBetween(8, 22));
            cartsTable.AddRow(
                SqlLiteral.Integer(cartsTable.NextId),
                SqlLiteral.Integer(random.Pick(shoppingAccounts).Id),
                SqlLiteral.Timestamp(createdAt),
                SqlLiteral.Timestamp(Earliest(createdAt.AddMinutes(random.Between(1, 4000)), LastInstant)),
                SqlLiteral.KeyList(lineIds));
        }
    }

    private static DateTimeOffset Earliest(DateTimeOffset first, DateTimeOffset second) => first <= second ? first : second;
}
