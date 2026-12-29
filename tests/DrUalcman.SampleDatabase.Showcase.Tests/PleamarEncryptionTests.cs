using Avalonia.Headless;
using Avalonia.Logging;
using Avalonia.Threading;
using DrUalcman.SampleDatabase.Generator.Schema;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Encryption;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.Statements;
using DrUalcman.SampleDatabase.Showcase.ViewModels;
using DrUalcman.SampleDatabase.Showcase.Views;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

[Collection(PleamarCopyCollection.NAME)]
public sealed class PleamarEncryptionTests(PleamarCopyFiles copy)
{
    private const int SEED_OF_THE_SIMULATOR = 2026;
    private const string PASSWORD_NOT_GIVEN_TEXT = "has not given its password";
    private const string WRONG_PASSWORD = "not the password of the sample";
    private static readonly TimeSpan NotificationPatience = TimeSpan.FromSeconds(60);

    private static readonly string[] EncryptedTablesOfTheModel =
        [EncryptionStatements.BANK_ACCOUNTS, EncryptionStatements.MEDICAL_CHECKS, EncryptionStatements.PAYMENT_CARDS, EncryptionStatements.PAYROLLS];

    [FactWithLicense(PleamarCopyFiles.LICENSE_VARIABLE)]
    public async Task An_encrypted_table_fails_without_the_password_and_is_read_once_it_is_given_with_OPEN_KEY_as_a_parameter()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start(copy.LicenseFile);
        await program.RestoreAsync(copy.FilesForThisProgram);
        ProgramWithThePassword pages = await ProgramWithThePassword.OpenAsync(program);
        EncryptedTablesPageViewModel encryptedTables = new EncryptedTablesPageViewModel(program.Engine, () => pages.Databases, () => pages.ThisCopy.Catalog,
            pages.StorePassword, program.RecordAsync);

        await encryptedTables.PageShownAsync();

        Assert.True(pages.StorePassword.IsAsked);
        Assert.False(encryptedTables.HasLockedStore);
        Assert.Equal(EncryptedTablesOfTheModel, encryptedTables.Tables.Select(table => table.Name));
        Assert.All(encryptedTables.Tables, table => Assert.Null(table.Rows));
        Assert.All(encryptedTables.Tables, table => Assert.EndsWith(", encrypted", table.CommentText));
        Assert.Contains("ENCRYPTED", encryptedTables.NothingRunsAloneText, StringComparison.OrdinalIgnoreCase);
        encryptedTables.SelectedTable = encryptedTables.Tables.Single(table => table.Name == EncryptionStatements.PAYROLLS);
        await encryptedTables.SelectedTableShown;
        StatementOutcome withoutThePassword = encryptedTables.TableRead!.Outcome;
        Assert.False(withoutThePassword.Succeeded);
        Assert.Contains(PASSWORD_NOT_GIVEN_TEXT, withoutThePassword.Message);
        Assert.Contains("Payrolls", withoutThePassword.Message);
        Assert.DoesNotContain(EncryptionStatements.PASSWORD_PARAMETER, withoutThePassword.Statement.Sql);

        pages.StorePassword.PasswordText = WRONG_PASSWORD;
        await pages.StorePassword.GiveThePasswordAsync();
        Assert.False(pages.StorePassword.Password.IsGiven);
        Assert.True(pages.StorePassword.HasAnswer);

        pages.StorePassword.PasswordText = EditionDatabasePlans.STORE_PASSWORD_OF_PLEAMAR;
        await pages.StorePassword.GiveThePasswordAsync();
        await pages.ThisCopy.LoadAsync();
        await encryptedTables.ReadAgainAsync();

        Assert.True(pages.StorePassword.IsGiven);
        Assert.Equal(string.Empty, pages.StorePassword.PasswordText);
        Assert.All(encryptedTables.Tables, table => Assert.True(table.Rows > 0, table.Name));
        Assert.StartsWith(EncryptionStatements.OpenKeyLine(SampleDatabaseNames.STORE), encryptedTables.TablesSql);
        Assert.Equal(EncryptionStatements.PAYROLLS, encryptedTables.SelectedTable!.Name);
        StatementOutcome withThePassword = encryptedTables.TableRead!.Outcome;
        Assert.True(withThePassword.Succeeded, withThePassword.Message);
        Assert.StartsWith(EncryptionStatements.OpenKeyLine(SampleDatabaseNames.STORE), withThePassword.Statement.Sql);
        Assert.Equal(EncryptionStatements.ROWS_READ, JsonRows.Of(withThePassword.RowsJson).Count);
        foreach (string tableName in EncryptedTablesOfTheModel)
        {
            StatementOutcome read = await EncryptedTablesReader.ReadTableAsync(program.Engine.Databases, SampleDatabaseNames.STORE, tableName,
                pages.StorePassword.Password);
            Assert.True(read.Succeeded, tableName + Environment.NewLine + read.Message);
            Assert.NotEmpty(JsonRows.Of(read.RowsJson));
        }
        Assert.Null(pages.ThisCopy.Databases[0].Note);
        Assert.Contains(pages.ThisCopy.CatalogQueriesThatRan, query => EncryptionStatements.UsesThePassword(query));
        AssertThePasswordIsNeverShown(program, pages.ThisCopy.CatalogQueriesThatRan);
        Assert.Equal(2, program.StatementsThatRan.Count(outcome => !outcome.Succeeded));
        Assert.All(program.StatementsThatRan, outcome => Assert.False(outcome.HasWarning, outcome.Message));
    }

    [FactWithLicense(PleamarCopyFiles.LICENSE_VARIABLE)]
    public async Task LISTEN_on_Store_fails_without_the_password_and_listens_with_it_while_Warehouse_listens_in_both()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start(copy.LicenseFile);
        await program.RestoreAsync(copy.FilesForThisProgram);
        ProgramWithThePassword pages = await ProgramWithThePassword.OpenAsync(program);
        await using LiveActivityPageViewModel liveActivity = new LiveActivityPageViewModel(program.Engine, () => pages.Databases, program.RecordAsync,
            () => Task.CompletedTask, new Random(SEED_OF_THE_SIMULATOR), pages.StorePassword);

        await liveActivity.PageShownAsync();

        StatementOutcome storeWithoutThePassword = program.StatementsThatRan.Single(outcome => !outcome.Succeeded);
        Assert.Contains(PASSWORD_NOT_GIVEN_TEXT, storeWithoutThePassword.Message);
        Assert.Contains("USE Store;", storeWithoutThePassword.Statement.Sql);
        Assert.True(liveActivity.IsListening, liveActivity.ListeningText);
        Assert.StartsWith("The engine did not accept all of it", liveActivity.ListeningText);
        Assert.True(pages.StorePassword.IsAsked);

        pages.StorePassword.PasswordText = EditionDatabasePlans.STORE_PASSWORD_OF_PLEAMAR;
        await pages.StorePassword.GiveThePasswordAsync();
        await liveActivity.StartListeningAsync();
        int failuresBeforeTheOrder = program.StatementsThatRan.Count(outcome => !outcome.Succeeded);
        SimulatorActionResult order = (await liveActivity.RunSimulatorActionAsync(SimulatorAction.Order))!;
        DateTime giveUpAt = DateTime.UtcNow + NotificationPatience;
        ReceivedNotification? orderPlaced = null;
        while (orderPlaced is null && DateTime.UtcNow < giveUpAt)
        {
            await Task.Delay(200);
            orderPlaced = liveActivity.NotificationsReceived().FirstOrDefault(notification => !notification.IsEvent
                && notification.Channel == ActivityChannels.ORDER_PLACED
                && string.Equals(notification.Database, SampleDatabaseNames.STORE, StringComparison.OrdinalIgnoreCase));
        }

        Assert.StartsWith(EncryptionStatements.OpenKeyLine(SampleDatabaseNames.STORE), liveActivity.ListenStatements[0].Sql);
        Assert.False(EncryptionStatements.UsesThePassword(liveActivity.ListenStatements[1]));
        Assert.Equal("Listening on a session of its own, which ends when you leave this screen. Every notification is added on top as it arrives.",
            liveActivity.ListeningText);
        Assert.Equal(1, failuresBeforeTheOrder);
        Assert.True(order.Succeeded, order.WhatItDid);
        Assert.NotNull(orderPlaced);
        AssertThePasswordIsNeverShown(program, liveActivity.ListenStatements);
        Assert.Equal(1, program.StatementsThatRan.Count(outcome => !outcome.Succeeded));
        Assert.All(program.StatementsThatRan, outcome => Assert.False(outcome.HasWarning, outcome.Message));
    }

    [FactWithLicense(PleamarCopyFiles.LICENSE_VARIABLE, MareaCopyFiles.LICENSE_VARIABLE)]
    public async Task With_Marea_the_screen_says_with_the_message_of_the_engine_that_Store_is_not_used_and_does_not_ask_the_password()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start(Environment.GetEnvironmentVariable(MareaCopyFiles.LICENSE_VARIABLE));
        await program.RestoreAsync(copy.FilesForThisProgram);
        ProgramWithThePassword pages = await ProgramWithThePassword.OpenAsync(program);
        EncryptedTablesPageViewModel encryptedTables = new EncryptedTablesPageViewModel(program.Engine, () => pages.Databases, () => pages.ThisCopy.Catalog,
            pages.StorePassword, program.RecordAsync);

        await encryptedTables.PageShownAsync();

        Assert.Equal(SampleCopyEdition.Pleamar, pages.Databases.Edition);
        Assert.True(encryptedTables.HasLockedStore);
        Assert.EndsWith(pages.ThisCopy.Catalog!.Database(SampleDatabaseNames.STORE)!.UnreadableCatalogMessage!, encryptedTables.LockedStoreText);
        Assert.Equal("https://ambesasql.com/dashboard/licenses?trial=pleamar", encryptedTables.TrialLink);
        Assert.Empty(encryptedTables.Tables);
        Assert.False(pages.StorePassword.IsAsked);
        Assert.Empty(program.StatementsThatRan.Skip(copy.FilesForThisProgram.Count));
    }

    [FactWithLicense(PleamarCopyFiles.LICENSE_VARIABLE)]
    public async Task The_window_asks_the_password_and_shows_Encrypted_tables_for_the_copy_of_Pleamar_without_warnings_of_Avalonia()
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
                Assert.True(mainWindowViewModel.StorePassword!.IsAsked);

                mainWindowViewModel.SelectedPage = mainWindowViewModel.Pages.First(page => page.Title == EncryptedTablesPageViewModel.PAGE_TITLE);
                await mainWindowViewModel.PageChange;
                EncryptedTablesPageViewModel encryptedTables = Assert.IsType<EncryptedTablesPageViewModel>(mainWindowViewModel.CurrentPage);
                encryptedTables.SelectedTable = encryptedTables.Tables.First();
                await encryptedTables.SelectedTableShown;
                Dispatcher.UIThread.RunJobs();
                Assert.False(encryptedTables.TableRead!.Outcome.Succeeded);

                mainWindowViewModel.StorePassword.PasswordText = EditionDatabasePlans.STORE_PASSWORD_OF_PLEAMAR;
                await mainWindowViewModel.StorePassword.GiveThePasswordAsync();
                Dispatcher.UIThread.RunJobs();
                Assert.True(encryptedTables.TableRead!.Outcome.Succeeded, encryptedTables.TableRead.Outcome.Message);
                Assert.All(encryptedTables.Tables, table => Assert.NotNull(table.Rows));

                mainWindowViewModel.SelectedPage = mainWindowViewModel.Pages.First(page => page.Title == LiveActivityPageViewModel.PAGE_TITLE);
                await mainWindowViewModel.PageChange;
                Dispatcher.UIThread.RunJobs();
                LiveActivityPageViewModel liveActivity = Assert.IsType<LiveActivityPageViewModel>(mainWindowViewModel.CurrentPage);
                Assert.StartsWith("Listening on a session of its own", liveActivity.ListeningText);

                Assert.Equal(
                    [MainWindowViewModel.THIS_COPY_PAGE_TITLE, LiveActivityPageViewModel.PAGE_TITLE, SalesReadsPageViewModel.PAGE_TITLE,
                     JobsPageViewModel.PAGE_TITLE, EventsPageViewModel.PAGE_TITLE, RowExpiryPageViewModel.PAGE_TITLE,
                     EncryptedTablesPageViewModel.PAGE_TITLE, MainWindowViewModel.RESTORE_PAGE_TITLE],
                    mainWindowViewModel.Pages.Select(page => page.Title));
                Assert.All(mainWindowViewModel.StatementsThatRan,
                    outcome => Assert.DoesNotContain(EditionDatabasePlans.STORE_PASSWORD_OF_PLEAMAR, outcome.Statement.Sql + outcome.Message));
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

    private static void AssertThePasswordIsNeverShown(ProgramUnderTest program, IEnumerable<ShownStatement> statementsShownOnTheScreen)
    {
        Assert.All(program.StatementsThatRan,
            outcome => Assert.DoesNotContain(EditionDatabasePlans.STORE_PASSWORD_OF_PLEAMAR, outcome.Statement.Sql + outcome.Message));
        Assert.All(program.StatementsThatRan, outcome => Assert.DoesNotContain(WRONG_PASSWORD, outcome.Statement.Sql + outcome.Message));
        Assert.All(statementsShownOnTheScreen, statement => Assert.DoesNotContain(EditionDatabasePlans.STORE_PASSWORD_OF_PLEAMAR, statement.Sql));
    }

    private sealed class ProgramWithThePassword
    {
        private ProgramWithThePassword(ProgramUnderTest program)
        {
            StorePassword = new StorePasswordViewModel(program.Engine, new StorePassword(), () => ThisCopy?.Catalog, program.RecordAsync, () => Task.CompletedTask);
            ThisCopy = new ThisCopyPageViewModel(program.Engine, StorePassword);
        }

        public StorePasswordViewModel StorePassword { get; }

        public ThisCopyPageViewModel ThisCopy { get; }

        public ActivityDatabases Databases { get; private set; } = new ActivityDatabases(SampleCopyEdition.Pleamar, SampleDatabaseNames.STORE, null);

        public static async Task<ProgramWithThePassword> OpenAsync(ProgramUnderTest program)
        {
            ProgramWithThePassword pages = new ProgramWithThePassword(program);
            await pages.ThisCopy.LoadAsync();
            pages.Databases = ActivityDatabases.Of(pages.ThisCopy.RecognizedCopy, pages.ThisCopy.Catalog)!;
            return pages;
        }
    }
}
