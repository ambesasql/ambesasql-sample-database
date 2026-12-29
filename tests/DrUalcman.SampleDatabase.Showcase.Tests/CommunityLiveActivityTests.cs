using System.Text.Json;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.Statements;
using DrUalcman.SampleDatabase.Showcase.ViewModels;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

[Collection(CommunityCopyCollection.NAME)]
public sealed class CommunityLiveActivityTests(CommunityCopyFiles copy)
{
    private const int SIMULATED_ORDERS = 5;
    private const int SEED_OF_THE_SIMULATOR = 2026;
    private static readonly TimeSpan NotificationPatience = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task The_simulator_places_N_orders_and_N_order_placed_notifications_arrive_with_what_just_happened()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start();
        await program.RestoreAsync(copy.Files);
        await using LiveActivityPageViewModel liveActivity = await OpenLiveActivityAsync(program);

        Assert.True(liveActivity.IsListening);
        string listenSql = Assert.Single(liveActivity.ListenStatements).Sql;
        Assert.Contains("USE DrUalcman;", listenSql);
        Assert.Contains("LISTEN low_stock;", listenSql);
        List<long> placedOrderNumbers = [];
        for (int orderPosition = 0; orderPosition < SIMULATED_ORDERS; orderPosition++)
        {
            SimulatorActionResult result = (await liveActivity.RunSimulatorActionAsync(SimulatorAction.Order))!;
            Assert.True(result.Succeeded, result.WhatItDid);
            placedOrderNumbers.Add(OrderNumberOf(result));
        }

        IReadOnlyList<ReceivedNotification> orderNotifications =
            await WaitForNotificationsAsync(liveActivity, ActivityChannels.ORDER_PLACED, SIMULATED_ORDERS);
        Assert.Equal(placedOrderNumbers.Order(), orderNotifications.Select(notification => long.Parse(notification.Payload)).Order());
        Assert.All(orderNotifications, notification => Assert.Equal(SampleDatabaseNames.COMMUNITY_DATABASE, notification.Database, ignoreCase: true));
        Assert.Equal(SIMULATED_ORDERS, liveActivity.OrdersPlaced);

        await liveActivity.ShowWhatJustHappenedAsync(orderNotifications[0]);
        WhatJustHappened whatJustHappened = liveActivity.WhatJustHappened!;
        Assert.Equal($"The order {orderNotifications[0].Payload}", whatJustHappened.Title);
        Assert.Contains("OrderLines_take_stock", whatJustHappened.Explanation);
        Assert.All(whatJustHappened.Reads, read => Assert.True(read.Outcome.Succeeded, read.Outcome.Message));
        JsonElement order = Assert.Single(JsonRows.Of(whatJustHappened.Reads[0].Outcome.RowsJson));
        Assert.Equal(JsonValueKind.Object, JsonRows.PropertyOf(order, "Customer")!.Value.ValueKind);
        JsonElement line = Assert.Single(JsonRows.PropertyOf(order, "Lines")!.Value.EnumerateArray().ToList());
        Assert.Equal(JsonValueKind.Object, JsonRows.PropertyOf(line, "Variant")!.Value.ValueKind);
        JsonElement stock = Assert.Single(JsonRows.Of(whatJustHappened.Reads[1].Outcome.RowsJson));
        Assert.Equal(ActivityStatements.MAIN_WAREHOUSE_CODE, JsonRows.TextOf(stock, "Warehouse"));

        await liveActivity.PageLeftAsync();
        Assert.False(liveActivity.IsListening);
        Assert.Contains(program.StatementsThatRan, outcome => outcome.Statement == ActivityStatements.StopListening && outcome.Succeeded);
        AssertNoWarningAndNoFailure(program.StatementsThatRan);
    }

    [Fact]
    public async Task A_sale_below_the_minimum_gives_low_stock_a_flagged_review_gives_review_flagged_and_the_simulator_starts_and_stops()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start();
        await program.RestoreAsync(copy.Files);
        await using LiveActivityPageViewModel liveActivity = await OpenLiveActivityAsync(program);

        SimulatorActionResult sale = (await liveActivity.RunSimulatorActionAsync(SimulatorAction.SaleBelowTheMinimum))!;
        SimulatorActionResult review = (await liveActivity.RunSimulatorActionAsync(SimulatorAction.FlaggedReview))!;

        Assert.True(sale.Succeeded, sale.WhatItDid);
        Assert.True(review.Succeeded, review.WhatItDid);
        ReceivedNotification lowStock = (await WaitForNotificationsAsync(liveActivity, ActivityChannels.LOW_STOCK, 1))[0];
        ReceivedNotification flaggedReview = (await WaitForNotificationsAsync(liveActivity, ActivityChannels.REVIEW_FLAGGED, 1))[0];
        Assert.EndsWith(" in " + ActivityStatements.MAIN_WAREHOUSE_CODE, lowStock.Payload);

        await liveActivity.ShowWhatJustHappenedAsync(lowStock);
        JsonElement stock = Assert.Single(JsonRows.Of(liveActivity.WhatJustHappened!.Reads[0].Outcome.RowsJson));
        Assert.True(JsonRows.IntegerOf(stock, "Quantity") < JsonRows.IntegerOf(stock, "MinimumQuantity"));
        await liveActivity.ShowWhatJustHappenedAsync(flaggedReview);
        JsonElement flagged = Assert.Single(JsonRows.Of(liveActivity.WhatJustHappened!.Reads[0].Outcome.RowsJson));
        Assert.True(JsonRows.IsTrue(flagged, "Flagged"));

        int ordersBeforeTheLoop = liveActivity.OrdersPlaced;
        liveActivity.SelectedPace = SimulatorPace.All[^1];
        liveActivity.StartSimulator();
        Assert.True(liveActivity.IsSimulating);
        await WaitUntilAsync(() => liveActivity.OrdersPlaced >= ordersBeforeTheLoop + 2);
        await liveActivity.StopSimulatorAsync();
        Assert.False(liveActivity.IsSimulating);
        Assert.True(liveActivity.CanStartSimulator);

        await liveActivity.PageLeftAsync();
        AssertNoWarningAndNoFailure(program.StatementsThatRan);
    }

    [Theory]
    [InlineData(EmbeddedEngineStorage.Disk)]
    [InlineData(EmbeddedEngineStorage.Memory)]
    public async Task A_cancelled_read_gives_the_cancellation_of_the_engine_and_the_screen_goes_on_with_the_three_reads(EmbeddedEngineStorage storage)
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start(null, storage);
        await program.RestoreAsync(copy.Files);
        ActivityDatabases databases = await ActivityDatabasesOfAsync(program);
        SalesReadsPageViewModel reads = new SalesReadsPageViewModel(program.Engine, () => databases, program.RecordAsync);
        await reads.PageShownAsync();
        Assert.Equal(3, reads.Reads.Count);
        Assert.Contains("sql/community/queries/", reads.QueriesOfTheEditionText);

        ReadOnRequestViewModel topSelling = reads.Reads[1];
        Task running = topSelling.RunAsync();
        topSelling.Cancel();
        await running;

        Assert.True(topSelling.Result!.Outcome.Cancelled, topSelling.Result.Outcome.Message);
        Assert.False(topSelling.IsRunning);
        Assert.StartsWith("Cancelled after", topSelling.ElapsedText);
        foreach (ReadOnRequestViewModel read in reads.Reads)
        {
            await read.RunAsync();
            Assert.True(read.Result!.Outcome.Succeeded, read.Result.Outcome.Message);
            Assert.True(read.Result.HasRows, read.Statement.Sql);
        }
        AssertNoWarningAndNoFailure(program.StatementsThatRan.Where(outcome => !outcome.Cancelled));
    }

    private static async Task<LiveActivityPageViewModel> OpenLiveActivityAsync(ProgramUnderTest program)
    {
        ActivityDatabases databases = await ActivityDatabasesOfAsync(program);
        LiveActivityPageViewModel liveActivity = new LiveActivityPageViewModel(program.Engine, () => databases, program.RecordAsync,
            () => Task.CompletedTask, new Random(SEED_OF_THE_SIMULATOR));
        await liveActivity.PageShownAsync();
        return liveActivity;
    }

    private static async Task<ActivityDatabases> ActivityDatabasesOfAsync(ProgramUnderTest program)
    {
        ThisCopyPageViewModel thisCopy = await program.OpenThisCopyPageAsync();
        ActivityDatabases databases = ActivityDatabases.Of(thisCopy.RecognizedCopy, thisCopy.Catalog)!;
        Assert.Equal(SampleCopyEdition.Community, databases.Edition);
        return databases;
    }

    private static long OrderNumberOf(SimulatorActionResult result)
    {
        StatementOutcome insert = result.Outcomes[^1];
        long orderNumber = JsonRows.IntegerOf(Assert.Single(JsonRows.Of(insert.RowsJson)), "OrderNumber")!.Value;
        return orderNumber;
    }

    private static async Task<IReadOnlyList<ReceivedNotification>> WaitForNotificationsAsync(LiveActivityPageViewModel liveActivity, string channel,
        int expectedCount)
    {
        List<ReceivedNotification> received = [];
        await WaitUntilAsync(() =>
        {
            received = liveActivity.NotificationsReceived().Where(notification => notification.Channel == channel).ToList();
            return received.Count >= expectedCount;
        });
        Assert.Equal(expectedCount, received.Count);
        return received;
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        DateTime giveUpAt = DateTime.UtcNow + NotificationPatience;
        bool met = condition();
        while (!met && DateTime.UtcNow < giveUpAt)
        {
            await Task.Delay(100);
            met = condition();
        }
        Assert.True(met, "The condition was not met in time.");
    }

    private static void AssertNoWarningAndNoFailure(IEnumerable<StatementOutcome> outcomes)
    {
        Assert.All(outcomes, outcome =>
        {
            Assert.False(outcome.HasWarning, outcome.Statement.Sql + Environment.NewLine + outcome.Message);
            Assert.True(outcome.Succeeded, outcome.Statement.Sql + Environment.NewLine + outcome.Message);
        });
    }
}
