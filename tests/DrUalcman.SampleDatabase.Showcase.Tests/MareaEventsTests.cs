using Avalonia.Headless;
using Avalonia.Logging;
using Avalonia.Threading;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.Events;
using DrUalcman.SampleDatabase.Showcase.RowExpiry;
using DrUalcman.SampleDatabase.Showcase.ViewModels;
using DrUalcman.SampleDatabase.Showcase.Views;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

[Collection(MareaCopyCollection.NAME)]
public sealed class MareaEventsTests(MareaCopyFiles copy)
{
    private const int SEED_OF_THE_SIMULATOR = 2026;

    private static readonly string[] FlowsOfTheModel =
    [
        "Store.OrderPlaced → Warehouse.ReserveStock", "Store.ReturnRequested → Warehouse.ExpectReturn", "Store.VariantAdded → Warehouse.AddItem",
        "Warehouse.OrderShipped → Store.MarkShipped", "Warehouse.StockReceived → Store.AnswerBackInStock"
    ];

    private static readonly string[] ExpiriesOfTheModel =
    [
        "Store.AccessLog VisitedAt INTERVAL '90' DAY AccessLogArchive",
        "Store.Carts LastUsedAt INTERVAL '60' DAY -",
        "Store.TournamentReservations ReservedAt INTERVAL '48' HOUR -",
        "Store.WebSessions LastUsedAt INTERVAL '30' DAY -"
    ];

    [FactWithLicense(MareaCopyFiles.LICENSE_VARIABLE)]
    public async Task An_order_goes_to_Warehouse_as_a_reservation_and_comes_back_shipped_with_its_survey_without_FAILED_in_the_logs()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start(copy.LicenseFile);
        ActivityDatabases databases = await RestoreAsync(program);
        await using EventsPageViewModel eventsPage = new EventsPageViewModel(program.Engine, () => databases, program.RecordAsync,
            new Random(SEED_OF_THE_SIMULATOR));
        await eventsPage.PageShownAsync();

        Assert.Equal(FlowsOfTheModel, eventsPage.Flows.Select(flow => $"{flow.SentFrom}.{flow.EventName} → {flow.LinkText}"));
        Assert.All(eventsPage.Flows, flow => Assert.Equal("ACTIVE", flow.EventStatus));
        Assert.All(eventsPage.Flows, flow => Assert.Equal("ACTIVE", flow.LinkStatus));
        Assert.All(eventsPage.Flows, flow => Assert.StartsWith("Remanso: ", flow.InsteadInRemanso));
        Assert.Equal("Remanso: the job TakeStock, every five minutes", eventsPage.Flows[0].InsteadInRemanso);
        Assert.False(eventsPage.HasNotLicensedEvents);
        Assert.True(eventsPage.CanFollowAnOrder);

        await eventsPage.FollowAnOrderAsync();
        OrderJourneyOutcome reserved = Assert.IsType<OrderJourneyOutcome>(eventsPage.LastJourney);
        Assert.True(reserved.Reserved, eventsPage.JourneyStateText);
        Assert.True(eventsPage.CanShipTheOrder);
        await eventsPage.ShipTheOrderAsync();

        OrderJourneyOutcome journey = Assert.IsType<OrderJourneyOutcome>(eventsPage.LastJourney);
        Assert.True(journey.Shipped, eventsPage.JourneyStateText);
        Assert.True(journey.ShippedInStoreWithItsSurvey, eventsPage.JourneyStateText);
        Assert.Equal(4, eventsPage.JourneySteps.Count);
        Assert.Contains($"WHERE OrderNumber = {journey.OrderNumber};", eventsPage.JourneySteps[1].Read.Outcome.Statement.Sql);
        Assert.Contains("INSERT INTO Shipments", eventsPage.JourneySteps[2].Read.Outcome.Statement.Sql);
        Assert.Contains(eventsPage.LogEntries, entry => entry.EventName == SampleEvents.ORDER_PLACED && entry.Action == EventLogActions.DONE
            && entry.LoggedIn == SampleDatabaseNames.WAREHOUSE);
        Assert.Contains(eventsPage.LogEntries, entry => entry.EventName == SampleEvents.ORDER_SHIPPED && entry.Action == EventLogActions.DONE
            && entry.LoggedIn == SampleDatabaseNames.STORE);
        Assert.DoesNotContain(eventsPage.LogEntries, entry => entry.IsFailed);
        Assert.All(eventsPage.LogEntries, entry => Assert.NotEqual(string.Empty, entry.Meaning));
        Assert.Equal(eventsPage.LogEntries.OrderByDescending(entry => entry.LoggedAt), eventsPage.LogEntries);
        AssertNoWarningAndNoFailure(program);
    }

    [FactWithLicense(MareaCopyFiles.LICENSE_VARIABLE)]
    public async Task The_row_expiries_are_those_of_the_model_with_their_passes_and_the_archive_of_the_access_log()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start(copy.LicenseFile);
        ActivityDatabases databases = await RestoreAsync(program);
        RowExpiryPageViewModel rowExpiryPage = new RowExpiryPageViewModel(program.Engine, () => databases, program.RecordAsync);
        await rowExpiryPage.PageShownAsync();

        Assert.Equal(ExpiriesOfTheModel,
            rowExpiryPage.Tables.Select(table => $"{table.DatabaseAndTable} {table.Column} {table.After} {table.Target ?? "-"}"));
        Assert.All(rowExpiryPage.Tables, table => Assert.Equal("ACTIVE", table.Status));
        Assert.All(rowExpiryPage.Tables, table => Assert.NotNull(table.NextPass));
        Assert.All(rowExpiryPage.Tables, table => Assert.StartsWith("Remanso: ", table.InsteadInRemanso));
        TableWithExpiry accessLog = rowExpiryPage.Tables.Single(table => table.Table == "AccessLog");
        Assert.NotNull(accessLog.RowsOfTheTarget);
        Assert.False(rowExpiryPage.HasNotLicensedExpiries);

        rowExpiryPage.SelectedTable = accessLog;
        await rowExpiryPage.SelectedTableShown;

        Assert.Contains("WHERE JOB_TYPE = 'TTL' AND JOB_NAME = 'AccessLog'", rowExpiryPage.PassesSql);
        Assert.All(rowExpiryPage.SelectedTablePasses, pass => Assert.Equal("OK", pass.Result));
        AssertNoWarningAndNoFailure(program);
    }

    [FactWithLicense(MareaCopyFiles.LICENSE_VARIABLE)]
    public async Task The_window_shows_Events_and_Row_expiry_for_the_copy_of_Marea_without_warnings_of_Avalonia()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start(copy.LicenseFile);
        await program.RestoreAsync(copy.FilesForThisProgram);
        AvaloniaWarningCollector warningCollector = new AvaloniaWarningCollector();
        ILogSink? previousSink = Logger.Sink;
        Logger.Sink = warningCollector;
        HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(HeadlessApplication));
        try
        {
            await session.Dispatch(async () =>
            {
                OpenedEngine engineOfTheTest = new OpenedEngine(program.Engine.Mode, program.Engine.Databases, program.Engine.Description, null,
                    program.Engine.StorageOfTheEmbeddedEngine);
                MainWindowViewModel mainWindowViewModel = new MainWindowViewModel(program.Dialogs, _ => engineOfTheTest);
                MainWindow mainWindow = new MainWindow { DataContext = mainWindowViewModel };
                mainWindow.Show();
                await mainWindowViewModel.OpenEngineAsync(engineOfTheTest);
                Dispatcher.UIThread.RunJobs();

                mainWindowViewModel.SelectedPage = mainWindowViewModel.Pages.First(page => page.Title == EventsPageViewModel.PAGE_TITLE);
                await mainWindowViewModel.PageChange;
                EventsPageViewModel eventsPage = Assert.IsType<EventsPageViewModel>(mainWindowViewModel.CurrentPage);
                await eventsPage.FollowAnOrderAsync();
                Dispatcher.UIThread.RunJobs();
                await eventsPage.ShipTheOrderAsync();
                Dispatcher.UIThread.RunJobs();

                mainWindowViewModel.SelectedPage = mainWindowViewModel.Pages.First(page => page.Title == RowExpiryPageViewModel.PAGE_TITLE);
                await mainWindowViewModel.PageChange;
                RowExpiryPageViewModel rowExpiryPage = Assert.IsType<RowExpiryPageViewModel>(mainWindowViewModel.CurrentPage);
                rowExpiryPage.SelectedTable = rowExpiryPage.Tables.First();
                await rowExpiryPage.SelectedTableShown;
                Dispatcher.UIThread.RunJobs();

                mainWindowViewModel.SelectedPage = mainWindowViewModel.Pages.First(page => page.Title == LiveActivityPageViewModel.PAGE_TITLE);
                await mainWindowViewModel.PageChange;
                Dispatcher.UIThread.RunJobs();

                Assert.True(eventsPage.LastJourney!.ShippedInStoreWithItsSurvey, eventsPage.JourneyStateText);
                Assert.Equal(
                    [MainWindowViewModel.THIS_COPY_PAGE_TITLE, LiveActivityPageViewModel.PAGE_TITLE, SalesReadsPageViewModel.PAGE_TITLE,
                     JobsPageViewModel.PAGE_TITLE, EventsPageViewModel.PAGE_TITLE, RowExpiryPageViewModel.PAGE_TITLE, MainWindowViewModel.RESTORE_PAGE_TITLE],
                    mainWindowViewModel.Pages.Select(page => page.Title));
                await mainWindowViewModel.DisposeAsync();
                mainWindow.Close();
                return true;
            }, CancellationToken.None);
        }
        finally
        {
            await Task.Run(session.Dispose);
            Logger.Sink = previousSink;
        }

        Assert.Empty(warningCollector.Warnings);
    }

    private async Task<ActivityDatabases> RestoreAsync(ProgramUnderTest program)
    {
        await program.RestoreAsync(copy.FilesForThisProgram);
        ThisCopyPageViewModel thisCopy = await program.OpenThisCopyPageAsync();
        ActivityDatabases databases = ActivityDatabases.Of(thisCopy.RecognizedCopy, thisCopy.Catalog)!;
        Assert.Equal(new ActivityDatabases(SampleCopyEdition.Marea, SampleDatabaseNames.STORE, SampleDatabaseNames.WAREHOUSE), databases);
        return databases;
    }

    private static void AssertNoWarningAndNoFailure(ProgramUnderTest program)
    {
        Assert.All(program.StatementsThatRan, outcome => Assert.True(outcome.Succeeded && !outcome.HasWarning,
            outcome.Statement.Sql + Environment.NewLine + outcome.Message));
    }
}
