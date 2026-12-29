using System.Globalization;
using System.Text.Json;
using AmbesaSql.Entities.Interfaces.SQL;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Activity;

public sealed class OrderSimulator(IAmbesaSqlDatabases engineDatabases, ActivityDatabases databases, Random random)
{
    public const int MAX_ATTEMPTS = 20;
    public const int MAX_UNITS_OF_A_SIMULATED_LINE = 2;

    private long? LastProductKey;
    private long? LastCustomerKey;
    private long? LastReviewKey;

    public ActivityDatabases Databases { get; } = databases;

    public async Task<SimulatorActionResult> RunAsync(SimulatorAction action)
    {
        SimulatorActionResult result = action switch
        {
            SimulatorAction.FlaggedReview => await FlagReviewAsync(),
            SimulatorAction.SaleBelowTheMinimum => await SellBelowTheMinimumAsync(),
            _ => await PlaceOrderAsync()
        };
        return result;
    }

    public async Task<SimulatorActionResult> PlaceOrderAsync()
    {
        List<StatementOutcome> outcomes = [];
        SimulatorActionResult result;
        string? failure = await ReadLastKeysOnceAsync(outcomes);
        if (failure is not null)
        {
            result = new SimulatorActionResult(SimulatorAction.Order, false, failure, outcomes);
        }
        else
        {
            int quantity = random.Next(1, MAX_UNITS_OF_A_SIMULATED_LINE + 1);
            VariantSearch search = await FindVariantAsync(outcomes, candidate => candidate.CanBeSold(quantity));
            result = search.Variant is null
                ? new SimulatorActionResult(SimulatorAction.Order, false, search.Failure ?? $"No variant with stock was found in {MAX_ATTEMPTS} tries.", outcomes)
                : await InsertOrderAsync(SimulatorAction.Order, search.Variant, quantity, "A simulated order, in one INSERT with its line", outcomes);
        }
        return result;
    }

    public async Task<SimulatorActionResult> SellBelowTheMinimumAsync()
    {
        List<StatementOutcome> outcomes = [];
        SimulatorActionResult result;
        string? failure = Databases.HasWarehouse ? await ReadLastKeysOnceAsync(outcomes) : "Warehouse is not restored: there is no stock to leave below its minimum.";
        if (failure is not null)
        {
            result = new SimulatorActionResult(SimulatorAction.SaleBelowTheMinimum, false, failure, outcomes);
        }
        else
        {
            VariantSearch search = await FindVariantAsync(outcomes, candidate => candidate.QuantityThatLeavesItBelowItsMinimum() is not null);
            result = search.Variant is null
                ? new SimulatorActionResult(SimulatorAction.SaleBelowTheMinimum, false,
                    search.Failure ?? $"No variant at or over its minimum was found in {MAX_ATTEMPTS} tries.", outcomes)
                : await InsertOrderAsync(SimulatorAction.SaleBelowTheMinimum, search.Variant, search.Variant.QuantityThatLeavesItBelowItsMinimum()!.Value,
                    "A big sale that leaves the stock of its variant below the minimum", outcomes);
        }
        return result;
    }

    public async Task<SimulatorActionResult> FlagReviewAsync()
    {
        List<StatementOutcome> outcomes = [];
        string? failure = await ReadLastKeysOnceAsync(outcomes);
        long? flaggedReviewKey = null;
        int attempt = 0;
        while (failure is null && flaggedReviewKey is null && attempt < MAX_ATTEMPTS && LastReviewKey > 0)
        {
            long reviewKey = random.NextInt64(1, LastReviewKey.Value + 1);
            StatementOutcome outcome = await StatementRunner.RunShownAsync(engineDatabases, ActivityStatements.FlagReview(Databases, reviewKey));
            outcomes.Add(outcome);
            if (!outcome.Succeeded)
            {
                failure = outcome.Message;
            }
            else if (JsonRows.Of(outcome.RowsJson).Count == 1)
            {
                flaggedReviewKey = reviewKey;
            }
            attempt++;
        }
        SimulatorActionResult result = flaggedReviewKey is null
            ? new SimulatorActionResult(SimulatorAction.FlaggedReview, false, failure ?? $"No review left to flag was found in {MAX_ATTEMPTS} tries.", outcomes)
            : new SimulatorActionResult(SimulatorAction.FlaggedReview, true, $"Flagged the review {flaggedReviewKey}.", outcomes);
        return result;
    }

    private async Task<string?> ReadLastKeysOnceAsync(List<StatementOutcome> outcomes)
    {
        string? failure = null;
        if (LastProductKey is null)
        {
            StatementOutcome outcome = await StatementRunner.RunShownAsync(engineDatabases, ActivityStatements.LastKeys(Databases));
            outcomes.Add(outcome);
            IReadOnlyList<JsonElement> rows = JsonRows.Of(outcome.RowsJson);
            if (!outcome.Succeeded || rows.Count != 1)
            {
                failure = outcome.Succeeded ? "The last keys could not be read." : outcome.Message;
            }
            else
            {
                LastProductKey = JsonRows.IntegerOf(rows[0], "LastProduct") ?? 0;
                LastCustomerKey = JsonRows.IntegerOf(rows[0], "LastCustomer") ?? 0;
                LastReviewKey = JsonRows.IntegerOf(rows[0], "LastReview") ?? 0;
            }
        }
        return failure;
    }

    private async Task<VariantSearch> FindVariantAsync(List<StatementOutcome> outcomes, Func<SellableVariant, bool> fits)
    {
        SellableVariant? foundVariant = null;
        string? failure = null;
        int attempt = 0;
        while (foundVariant is null && failure is null && attempt < MAX_ATTEMPTS && LastProductKey > 0)
        {
            long productKey = random.NextInt64(1, LastProductKey.Value + 1);
            StatementOutcome productOutcome = await StatementRunner.RunShownAsync(engineDatabases, ActivityStatements.ProductByKey(Databases, productKey));
            outcomes.Add(productOutcome);
            IReadOnlyList<JsonElement> products = JsonRows.Of(productOutcome.RowsJson);
            if (!productOutcome.Succeeded)
            {
                failure = productOutcome.Message;
            }
            else if (products.Count == 1 && !JsonRows.IsTrue(products[0], "Discontinued"))
            {
                VariantSearch candidateSearch = await CandidateOfAsync(products[0], outcomes);
                failure = candidateSearch.Failure;
                foundVariant = candidateSearch.Variant is not null && fits(candidateSearch.Variant) ? candidateSearch.Variant : null;
            }
            attempt++;
        }
        VariantSearch search = new VariantSearch(foundVariant, failure);
        return search;
    }

    private async Task<VariantSearch> CandidateOfAsync(JsonElement product, List<StatementOutcome> outcomes)
    {
        List<JsonElement> variants = JsonRows.PropertyOf(product, "Variants") is JsonElement variantList && variantList.ValueKind == JsonValueKind.Array
            ? variantList.EnumerateArray().ToList()
            : [];
        SellableVariant? candidate = null;
        string? failure = null;
        if (variants.Count > 0)
        {
            JsonElement variant = variants[random.Next(variants.Count)];
            long variantKey = JsonRows.IntegerOf(variant, "Id") ?? 0;
            string sku = JsonRows.TextOf(variant, "Sku") ?? string.Empty;
            decimal unitPrice = (JsonRows.DecimalOf(product, "Price") ?? 0) + (JsonRows.DecimalOf(variant, "ExtraPrice") ?? 0);
            long? stockQuantity = null;
            long? minimumQuantity = null;
            if (Databases.WarehouseDatabase is string warehouseDatabase)
            {
                StatementOutcome stockOutcome = await StatementRunner.RunShownAsync(engineDatabases, ActivityStatements.StockOfSku(warehouseDatabase, sku));
                outcomes.Add(stockOutcome);
                IReadOnlyList<JsonElement> stockRows = JsonRows.Of(stockOutcome.RowsJson);
                failure = stockOutcome.Succeeded ? null : stockOutcome.Message;
                if (stockRows.Count == 1)
                {
                    stockQuantity = JsonRows.IntegerOf(stockRows[0], "Quantity");
                    minimumQuantity = JsonRows.IntegerOf(stockRows[0], "MinimumQuantity");
                }
            }
            candidate = failure is null && variantKey > 0 ? new SellableVariant(variantKey, sku, unitPrice, stockQuantity, minimumQuantity) : null;
        }
        VariantSearch search = new VariantSearch(candidate, failure);
        return search;
    }

    private async Task<SimulatorActionResult> InsertOrderAsync(SimulatorAction action, SellableVariant variant, int quantity, string whatItDoes,
        List<StatementOutcome> outcomes)
    {
        long customerKey = random.NextInt64(1, Math.Max(1, LastCustomerKey ?? 1) + 1);
        SimulatedOrderLine line = new SimulatedOrderLine(variant.VariantId, variant.Sku, quantity, variant.UnitPrice);
        StatementOutcome outcome = await StatementRunner.RunShownAsync(engineDatabases,
            ActivityStatements.PlaceOrder(Databases, customerKey, [line], DateTimeOffset.Now, whatItDoes));
        outcomes.Add(outcome);
        IReadOnlyList<JsonElement> rows = JsonRows.Of(outcome.RowsJson);
        string whatItDid = outcome.Message;
        long? placedOrderNumber = null;
        if (outcome.Succeeded && rows.Count == 1)
        {
            long orderNumber = JsonRows.IntegerOf(rows[0], "OrderNumber") ?? 0;
            string total = (JsonRows.DecimalOf(rows[0], "Total") ?? 0).ToString("0.00", CultureInfo.InvariantCulture);
            whatItDid = $"Placed the order {orderNumber} of the customer {customerKey}: {quantity} × {variant.Sku}, {total} in all.";
            placedOrderNumber = orderNumber;
        }
        SimulatorActionResult result = new SimulatorActionResult(action, outcome.Succeeded, whatItDid, outcomes, outcome.Succeeded ? line : null,
            placedOrderNumber);
        return result;
    }

    private sealed record VariantSearch(SellableVariant? Variant, string? Failure);
}
