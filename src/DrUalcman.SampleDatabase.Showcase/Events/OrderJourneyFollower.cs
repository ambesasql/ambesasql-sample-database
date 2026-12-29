using System.Text.Json;
using AmbesaSql.Entities.Interfaces.SQL;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Events;

public sealed class OrderJourneyFollower(IAmbesaSqlDatabases engineDatabases, ActivityDatabases databases, Random random)
{
    public const string SHIPPED_STATUS = "shipped";
    public static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan EventPatience = TimeSpan.FromSeconds(60);

    private readonly OrderSimulator Simulator = new OrderSimulator(engineDatabases, databases, random);

    public ActivityDatabases Databases { get; } = databases;

    public async Task<SimulatorActionResult> PlaceOrderAsync(Func<StatementOutcome, Task> statementRan)
    {
        SimulatorActionResult order = await Simulator.PlaceOrderAsync();
        foreach (StatementOutcome outcome in order.Outcomes)
        {
            await statementRan(outcome);
        }
        return order;
    }

    public Task<StatementOutcome?> WaitForTheReservationAsync(long orderNumber, CancellationToken cancellationToken)
    {
        Task<StatementOutcome?> waiting = WaitForRowsAsync(EventStatements.ReservationsOf(Databases.WarehouseDatabase!, orderNumber), _ => true,
            cancellationToken);
        return waiting;
    }

    public async Task<StatementOutcome> ShipAsync(long orderNumber)
    {
        StatementOutcome outcome = await StatementRunner.RunShownAsync(engineDatabases, EventStatements.Ship(Databases.WarehouseDatabase!, orderNumber));
        return outcome;
    }

    public Task<StatementOutcome?> WaitForTheSurveyAsync(long orderNumber, CancellationToken cancellationToken)
    {
        Task<StatementOutcome?> waiting = WaitForRowsAsync(EventStatements.OrderAndItsSurvey(Databases.StoreDatabase, orderNumber),
            row => string.Equals(JsonRows.TextOf(row, "Status"), SHIPPED_STATUS, StringComparison.OrdinalIgnoreCase)
                && JsonRows.TextOf(row, "SurveySentAt") is not null,
            cancellationToken);
        return waiting;
    }

    private async Task<StatementOutcome?> WaitForRowsAsync(ShownStatement statement, Func<JsonElement, bool> isThere, CancellationToken cancellationToken)
    {
        StatementOutcome? outcomeThatFoundIt = null;
        DateTimeOffset giveUpAt = DateTimeOffset.UtcNow + EventPatience;
        while (outcomeThatFoundIt is null && DateTimeOffset.UtcNow < giveUpAt && !cancellationToken.IsCancellationRequested)
        {
            StatementOutcome outcome = await StatementRunner.RunShownAsync(engineDatabases, statement);
            IReadOnlyList<JsonElement> rows = JsonRows.Of(outcome.RowsJson);
            if (!outcome.Succeeded || (rows.Count > 0 && rows.All(isThere)))
            {
                outcomeThatFoundIt = outcome;
            }
            else
            {
                await WaitQuietlyAsync(PollInterval, cancellationToken);
            }
        }
        return outcomeThatFoundIt;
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
