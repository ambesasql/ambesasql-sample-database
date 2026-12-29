using System.Globalization;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Events;
using DrUalcman.SampleDatabase.Showcase.ViewModels;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

[Collection(MareaCopyCollection.NAME)]
public sealed class MareaLiveActivityTests(MareaCopyFiles copy)
{
    private const int SEED_OF_THE_SIMULATOR = 2026;
    private static readonly TimeSpan EventPatience = TimeSpan.FromSeconds(60);

    [FactWithLicense(MareaCopyFiles.LICENSE_VARIABLE)]
    public async Task One_session_listens_to_Store_and_Warehouse_and_low_stock_arrives_when_the_event_OrderPlaced_reserves_the_units()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start(copy.LicenseFile);
        await program.RestoreAsync(copy.Files);
        ThisCopyPageViewModel thisCopy = await program.OpenThisCopyPageAsync();
        ActivityDatabases databases = ActivityDatabases.Of(thisCopy.RecognizedCopy, thisCopy.Catalog)!;
        await using LiveActivityPageViewModel liveActivity = new LiveActivityPageViewModel(program.Engine, () => databases, program.RecordAsync,
            () => Task.CompletedTask, new Random(SEED_OF_THE_SIMULATOR));

        await liveActivity.PageShownAsync();
        SimulatorActionResult sale = (await liveActivity.RunSimulatorActionAsync(SimulatorAction.SaleBelowTheMinimum))!;

        Assert.Equal(new ActivityDatabases(SampleCopyEdition.Marea, SampleDatabaseNames.STORE, SampleDatabaseNames.WAREHOUSE), databases);
        Assert.Equal(2, liveActivity.ListenStatements.Count);
        Assert.True(liveActivity.IsListening, liveActivity.ListeningText);
        Assert.True(sale.Succeeded, sale.WhatItDid);
        Assert.Contains("OrderPlaced", liveActivity.LowStockText);
        DateTime giveUpAt = DateTime.UtcNow + EventPatience;
        while (!HasBoth(liveActivity) && DateTime.UtcNow < giveUpAt)
        {
            await Task.Delay(200);
        }
        IReadOnlyList<ReceivedNotification> received = liveActivity.NotificationsReceived();
        Assert.Contains(received, notification => notification.Channel == ActivityChannels.ORDER_PLACED
            && string.Equals(notification.Database, SampleDatabaseNames.STORE, StringComparison.OrdinalIgnoreCase));
        Assert.Contains(received, notification => notification.Channel == ActivityChannels.LOW_STOCK
            && string.Equals(notification.Database, SampleDatabaseNames.WAREHOUSE, StringComparison.OrdinalIgnoreCase));
        Assert.All(program.StatementsThatRan, outcome => Assert.False(outcome.HasWarning, outcome.Message));
        Assert.All(program.StatementsThatRan, outcome => Assert.True(outcome.Succeeded, outcome.Statement.Sql + Environment.NewLine + outcome.Message));
    }

    [FactWithLicense(MareaCopyFiles.LICENSE_VARIABLE)]
    public async Task LISTEN_EVENT_OrderPlaced_receives_the_rows_of_the_order_and_What_just_happened_shows_them()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start(copy.LicenseFile);
        await program.RestoreAsync(copy.FilesForThisProgram);
        ThisCopyPageViewModel thisCopy = await program.OpenThisCopyPageAsync();
        ActivityDatabases databases = ActivityDatabases.Of(thisCopy.RecognizedCopy, thisCopy.Catalog)!;
        await using LiveActivityPageViewModel liveActivity = new LiveActivityPageViewModel(program.Engine, () => databases, program.RecordAsync,
            () => Task.CompletedTask, new Random(SEED_OF_THE_SIMULATOR));

        await liveActivity.PageShownAsync();
        SimulatorActionResult order = (await liveActivity.RunSimulatorActionAsync(SimulatorAction.Order))!;
        DateTime giveUpAt = DateTime.UtcNow + EventPatience;
        ReceivedNotification? orderPlaced = null;
        while (orderPlaced is null && DateTime.UtcNow < giveUpAt)
        {
            await Task.Delay(200);
            orderPlaced = liveActivity.NotificationsReceived()
                .FirstOrDefault(notification => notification.IsEvent && notification.Channel.Equals(SampleEvents.ORDER_PLACED, StringComparison.OrdinalIgnoreCase));
        }

        Assert.Contains("LISTEN EVENT OrderPlaced;", liveActivity.ListenStatements[0].Sql);
        Assert.Contains("LISTEN EVENT OrderShipped;", liveActivity.ListenStatements[1].Sql);
        Assert.True(order.Succeeded, order.WhatItDid);
        Assert.NotNull(orderPlaced);
        Assert.Equal(SampleDatabaseNames.STORE, orderPlaced.Database, StringComparer.OrdinalIgnoreCase);
        Assert.Equal("event", orderPlaced.KindText);
        Assert.Contains(order.OrderNumber!.Value.ToString(CultureInfo.InvariantCulture), orderPlaced.Payload);
        Assert.Contains(order.PlacedLine!.Sku, orderPlaced.Payload);
        await liveActivity.ShowWhatJustHappenedAsync(orderPlaced);
        Assert.True(liveActivity.WhatJustHappened!.HasEventData);
        Assert.Contains("ReserveStock", liveActivity.WhatJustHappened.Explanation);
        Assert.All(program.StatementsThatRan, outcome => Assert.True(outcome.Succeeded && !outcome.HasWarning,
            outcome.Statement.Sql + Environment.NewLine + outcome.Message));
    }

    private static bool HasBoth(LiveActivityPageViewModel liveActivity)
    {
        IReadOnlyList<ReceivedNotification> received = liveActivity.NotificationsReceived();
        bool hasBoth = received.Any(notification => notification.Channel == ActivityChannels.ORDER_PLACED)
            && received.Any(notification => notification.Channel == ActivityChannels.LOW_STOCK);
        return hasBoth;
    }
}
