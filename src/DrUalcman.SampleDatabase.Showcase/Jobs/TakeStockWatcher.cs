using System.Text.Json;
using AmbesaSql.Entities.Interfaces.SQL;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Jobs;

public sealed class TakeStockWatcher(IAmbesaSqlDatabases engineDatabases, ActivityDatabases databases, Random random)
{
    public static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);
    public static readonly TimeSpan PatienceAfterTheNextRun = TimeSpan.FromSeconds(90);
    public static readonly TimeSpan IntervalOfTakeStock = TimeSpan.FromMinutes(5);

    private readonly OrderSimulator Simulator = new OrderSimulator(engineDatabases, databases, random);

    public ActivityDatabases Databases { get; } = databases;

    public async Task<TakeStockOrder> PlaceOrderAsync(Func<StatementOutcome, Task> statementRan)
    {
        SimulatorActionResult order = await Simulator.PlaceOrderAsync();
        DateTimeOffset placedAt = DateTimeOffset.UtcNow;
        foreach (StatementOutcome outcome in order.Outcomes)
        {
            await statementRan(outcome);
        }
        long? stockBefore = order.PlacedLine is SimulatedOrderLine line ? await ReadStockAsync(line.Sku, statementRan) : null;
        TakeStockOrder placedOrder = new TakeStockOrder(order, placedAt, stockBefore);
        return placedOrder;
    }

    public async Task<long?> ReadStockAsync(string sku, Func<StatementOutcome, Task> statementRan)
    {
        long? quantity = null;
        if (Databases.WarehouseDatabase is string warehouseDatabase)
        {
            StatementOutcome outcome = await StatementRunner.RunShownAsync(engineDatabases,
                ActivityStatements.StockOfSkuIn(warehouseDatabase, sku, ActivityStatements.MAIN_WAREHOUSE_CODE));
            await statementRan(outcome);
            IReadOnlyList<JsonElement> rows = JsonRows.Of(outcome.RowsJson);
            quantity = rows.Count == 1 ? JsonRows.IntegerOf(rows[0], "Quantity") : null;
        }
        return quantity;
    }

    public async Task<JobRunsRead?> WaitForTheFirstRunAfterAsync(DateTimeOffset placedAt, DateTimeOffset giveUpAt, CancellationToken cancellationToken)
    {
        JobRunsRead? readWithTheRun = null;
        while (readWithTheRun is null && DateTimeOffset.UtcNow < giveUpAt && !cancellationToken.IsCancellationRequested)
        {
            JobRunsRead read = await JobsReader.ReadRunsAsync(engineDatabases, Databases.StoreDatabase, CommunityInsteadOfJobs.TAKE_STOCK_JOB);
            if (FirstRunAfter(read.Runs, placedAt) is not null)
            {
                readWithTheRun = read;
            }
            else
            {
                await WaitQuietlyAsync(PollInterval, cancellationToken);
            }
        }
        return readWithTheRun;
    }

    public static JobRun? FirstRunAfter(IReadOnlyList<JobRun> runs, DateTimeOffset placedAt)
    {
        JobRun? firstRun = runs
            .Where(run => run.StartedAt > placedAt && run.EndedAt is not null)
            .OrderBy(run => run.StartedAt)
            .FirstOrDefault();
        return firstRun;
    }

    public static DateTimeOffset GiveUpAt(DateTimeOffset? nextRun, DateTimeOffset placedAt)
    {
        DateTimeOffset expectedRun = nextRun is DateTimeOffset next && next > placedAt ? next : placedAt + IntervalOfTakeStock;
        DateTimeOffset giveUpAt = expectedRun + PatienceAfterTheNextRun;
        return giveUpAt;
    }

    private static async Task WaitQuietlyAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(delay, cancellationToken);
        }
        catch (OperationCanceledException)
        {
        }
    }
}
