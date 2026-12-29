using DrUalcman.SampleDatabase.Generator.Schema;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Dialogs;
using DrUalcman.SampleDatabase.Showcase.Encryption;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.Events;
using DrUalcman.SampleDatabase.Showcase.Licensing;
using DrUalcman.SampleDatabase.Showcase.Recognition;
using DrUalcman.SampleDatabase.Showcase.Statements;
using DrUalcman.SampleDatabase.Showcase.TwoServers;
using DrUalcman.SampleDatabase.Showcase.ViewModels;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

[Collection(PleamarCopyCollection.NAME)]
public sealed class ServerModeTests(PleamarCopyFiles copy)
{
    private const int SEED = 2026;
    private const string READER_USER = "showcase_reader";
    private const string READER_PASSWORD = "Judo-Reader-Of-Store-2026";
    private static readonly TimeSpan NotificationPatience = TimeSpan.FromSeconds(60);
    private static readonly SemaphoreSlim RestoreOnce = new SemaphoreSlim(1, 1);
    private static IReadOnlyList<StatementOutcome>? RestoreOutcomesOfThisRun;
    private static IReadOnlyList<ShownStatement>? PlannedRestoreOfThisRun;

    [FactWithServers]
    public async Task Connecting_trusts_the_own_certificate_by_its_fingerprint_and_restores_the_small_copy_with_the_path_the_server_reads()
    {
        IReadOnlyList<StatementOutcome> restoreOutcomes = await RestoreTheCopyOnTheServerOfStoreOnceAsync();
        TestServer server = TestServer.OfStore;
        OpenedEngine? connected = null;
        ServerConnectionFormViewModel form = new ServerConnectionFormViewModel(engine =>
        {
            connected = engine;
            return Task.CompletedTask;
        }, "7151", string.Empty);
        server.WriteIn(form, ConnectedServer.ADMIN_USER, server.DominusPassword);

        await form.ConnectAsync();

        Assert.Null(connected);
        Assert.True(form.AsksToTrustTheCertificate);
        Assert.Matches("^[0-9A-F]{64}$", form.UntrustedCertificateFingerprint!);
        Assert.Equal(string.Empty, form.Password);
        form.TrustTheCertificate();
        form.Password = server.DominusPassword;
        await form.ConnectAsync();
        await using OpenedEngine engine = connected ?? throw new InvalidOperationException(form.FailureMessage);
        Assert.True(engine.RestoresOnTheServer);
        Assert.Equal(form.CertificateFingerprint, engine.Server!.CertificateFingerprint);

        Assert.All(PlannedRestoreOfThisRun!, statement => Assert.Contains($"FROM '{Path.GetDirectoryName(copy.FilesForThisProgram[0])}{Path.DirectorySeparatorChar}DrUalcman-Pleamar-", statement.Sql));
        Assert.All(PlannedRestoreOfThisRun!, statement => Assert.DoesNotContain("LOCATION", statement.Sql));
        Assert.Equal(2, restoreOutcomes.Count);
        Assert.All(restoreOutcomes, outcome => Assert.True(outcome.Succeeded, outcome.Message));
        Assert.All(restoreOutcomes, outcome => Assert.False(outcome.HasWarning, outcome.Message));
        List<StatementOutcome> statementsThatRan = [];
        ThisCopyPageViewModel thisCopy = await OpenThisCopyAsync(engine);
        Assert.Equal(SampleCopyEdition.Pleamar, thisCopy.RecognizedCopy.Edition);
        LicenseBarViewModel licenseBar = new LicenseBarViewModel(engine, new FakeFileChooser(), outcome => Task.CompletedTask, () => Task.CompletedTask);
        await licenseBar.RefreshAsync();
        Assert.False(licenseBar.InstallsLicenses);
        Assert.True(licenseBar.ExplainsHowTheServerGetsItsLicense);
        Assert.Contains("PLEAMAR", licenseBar.LicenseSummary);
        licenseBar.WriteTheLicenseStatementCommand.Execute(null);
        Assert.False(licenseBar.WritesTheLicenseStatement);
        licenseBar.WrittenLicenseStatement = LicenseFileText.Read(Environment.GetEnvironmentVariable(PleamarCopyFiles.LICENSE_VARIABLE)!);
        await licenseBar.RunTheWrittenLicenseStatementAsync();
        Assert.Equal(LicenseBarViewModel.HOW_THE_SERVER_GETS_ITS_LICENSE, licenseBar.WrittenStatementProblem);

        ActivityDatabases databases = ActivityDatabases.Of(thisCopy.RecognizedCopy, thisCopy.Catalog)!;
        StorePasswordViewModel storePassword = await GiveThePasswordAsync(engine, thisCopy, statementsThatRan);
        await using LiveActivityPageViewModel liveActivity = new LiveActivityPageViewModel(engine, () => databases, outcome =>
        {
            statementsThatRan.Add(outcome);
            return Task.CompletedTask;
        }, () => Task.CompletedTask, new Random(SEED), storePassword);
        await liveActivity.PageShownAsync();
        SimulatorActionResult order = (await liveActivity.RunSimulatorActionAsync(SimulatorAction.Order))!;
        ReceivedNotification? orderPlaced = await WaitForAsync(() => liveActivity.NotificationsReceived().FirstOrDefault(notification =>
            !notification.IsEvent && notification.Channel == ActivityChannels.ORDER_PLACED));
        await liveActivity.PageLeftAsync();

        Assert.True(order.Succeeded, order.WhatItDid);
        Assert.NotNull(orderPlaced);
        Assert.All(statementsThatRan, outcome => Assert.True(outcome.Succeeded, outcome.Statement.Sql + Environment.NewLine + outcome.Message));
        Assert.All(statementsThatRan, outcome => Assert.DoesNotContain(EditionDatabasePlans.STORE_PASSWORD_OF_PLEAMAR, outcome.Statement.Sql + outcome.Message));
    }

    [FactWithServers]
    public async Task A_user_without_dominus_does_not_restore_and_opens_the_copy_already_restored()
    {
        await RestoreTheCopyOnTheServerOfStoreOnceAsync();
        TestServer server = TestServer.OfStore;
        await using (OpenedEngine dominus = await server.ConnectTrustingItsCertificateAsync())
        {
            StatementOutcome userCreated = await StatementRunner.RunAsync(dominus.Databases, new ShownStatement("A user of Store for the test", string.Empty),
                $"USE Store; DROP USER IF EXISTS {READER_USER}; CREATE USER {READER_USER} PASSWORD @password; " +
                $"GRANT CONNECT ON DATABASE Store TO {READER_USER}; GRANT procurator TO {READER_USER};", new { password = READER_PASSWORD });
            Assert.True(userCreated.Succeeded, userCreated.Message);
        }

        await using OpenedEngine reader = await server.ConnectTrustingItsCertificateAsync(READER_USER, READER_PASSWORD, SampleDatabaseNames.STORE);
        FakeFileChooser fileChooser = new FakeFileChooser();
        CopyPageViewModel restorePage = new CopyPageViewModel(reader, new ProgramDialogs(fileChooser, new FakeConfirmationAsker()), _ => Task.CompletedTask,
            () => Task.CompletedTask);
        await restorePage.LoadAsync();
        restorePage.ChooseCopyFilesFrom(copy.FilesForThisProgram);
        SampleCopyFile store = SampleCopyFileName.Parse(copy.FilesForThisProgram[0])!;
        StatementOutcome refused = await StatementRunner.RunShownAsync(reader.Databases, CopyStatements.Restore(store, null));
        List<StatementOutcome> statementsThatRan = [];
        ThisCopyPageViewModel thisCopy = await OpenThisCopyAsync(reader);
        LicenseBarViewModel licenseBar = new LicenseBarViewModel(reader, fileChooser, _ => Task.CompletedTask, () => Task.CompletedTask);

        Assert.False(reader.RestoresCopies);
        Assert.False(restorePage.RestoresCopies);
        Assert.False(restorePage.CanRestore);
        Assert.False(restorePage.CanDropTheCopy);
        Assert.False(licenseBar.InstallsLicenses);
        Assert.StartsWith("Only dominus restores", restorePage.ServerRestoreExplanation);
        Assert.False(refused.Succeeded);
        Assert.Contains("dominus", refused.Message, StringComparison.OrdinalIgnoreCase);
        Assert.True(thisCopy.IsSampleCopy, thisCopy.RecognizedCopy.HowItWasRecognized);
        Assert.Equal(SampleCopyEdition.Pleamar, thisCopy.RecognizedCopy.Edition);
    }

    [FactWithServers(needsTheServerOfHeadquarters: true)]
    public async Task Pleamar_with_two_servers_connects_the_links_of_Headquarters_and_a_new_entry_of_Store_arrives_as_its_summary()
    {
        await RestoreTheCopyOnTheServerOfStoreOnceAsync();
        TestServer serverOfStore = TestServer.OfStore;
        TestServer serverOfHeadquarters = TestServer.OfHeadquarters;
        string headquartersFile = copy.Files.Single(file => SampleCopyFileName.Parse(file)?.DatabaseName == SampleDatabaseNames.HEADQUARTERS);
        await using (OpenedEngine dominusOfHeadquarters = await serverOfHeadquarters.ConnectTrustingItsCertificateAsync())
        {
            StatementOutcome dropped = await StatementRunner.RunShownAsync(dominusOfHeadquarters.Databases, CopyStatements.Drop(SampleDatabaseNames.HEADQUARTERS));
            Assert.True(dropped.Succeeded, dropped.Message);
        }
        await using OpenedEngine engineOfStore = await serverOfStore.ConnectTrustingItsCertificateAsync();
        List<StatementOutcome> statementsThatRan = [];
        Func<StatementOutcome, Task> record = outcome =>
        {
            statementsThatRan.Add(outcome);
            return Task.CompletedTask;
        };
        ThisCopyPageViewModel thisCopy = await OpenThisCopyAsync(engineOfStore);
        StorePasswordViewModel storePassword = await GiveThePasswordAsync(engineOfStore, thisCopy, statementsThatRan);
        await using HeadquartersServer headquarters = new HeadquartersServer();
        FakeConfirmationAsker confirmationAsker = new FakeConfirmationAsker();
        await using HeadquartersPageViewModel headquartersPage = new HeadquartersPageViewModel(engineOfStore, headquarters,
            new ProgramDialogs(new FakeFileChooser(), confirmationAsker), record, new Random(SEED));

        Assert.Equal(serverOfStore.Address, headquartersPage.StoreServerAddress);
        Assert.Equal(engineOfStore.Server!.CertificateFingerprint, headquartersPage.StoreServerFingerprint);
        serverOfHeadquarters.WriteIn(headquartersPage.Server, ConnectedServer.ADMIN_USER, serverOfHeadquarters.DominusPassword);
        await headquartersPage.Server.ConnectAsync();
        headquartersPage.Server.TrustTheCertificate();
        headquartersPage.Server.Password = serverOfHeadquarters.DominusPassword;
        await headquartersPage.Server.ConnectAsync();
        Assert.True(headquartersPage.IsConnected, headquartersPage.Server.FailureMessage);
        Assert.True(headquartersPage.ChoosesTheFileOfHeadquarters);
        ThisCopyPageViewModel headquartersAlone = new ThisCopyPageViewModel(headquarters.Engine!);

        headquartersPage.ChooseTheFileOfHeadquarters(headquartersFile);
        Assert.Contains(SqlTextLiteral.Quote(headquartersFile), headquartersPage.PlannedRestore!.Sql);
        await headquartersPage.RestoreHeadquartersAsync();
        await headquartersAlone.LoadAsync();

        Assert.True(headquartersPage.HasHeadquarters, headquartersPage.HeadquartersText + " " + headquartersPage.RestoreText);
        Assert.False(headquartersAlone.IsSampleCopy);
        Assert.Equal(SampleCopyRecognizer.HEADQUARTERS_ALONE_EXPLANATION, headquartersAlone.RecognizedCopy.HowItWasRecognized);
        Assert.All(headquartersPage.Links, link => Assert.Equal("NO SERVER", link.Status));
        Assert.Equal(TwoServersStatements.LinksOfHeadquarters, headquartersPage.Links.Select(link => link.Name));

        await headquartersPage.GiveTheEventsToHeadquartersAsync();
        await headquartersPage.CreateTheLinksAgainAsync();

        Assert.Equal(2, confirmationAsker.QuestionsAsked.Count);
        Assert.All(headquartersPage.Links, link => Assert.True(link.IsConnected, $"{link.Name}: {link.Status}"));
        Assert.All(headquartersPage.Links, link => Assert.Equal(serverOfStore.Address, link.SourceServer));
        StatementOutcome droppedTheLinksOfTheCopy = statementsThatRan.First(outcome => outcome.Statement.Sql.Contains("DROP EVENT LINK IF EXISTS ReceiveDailySales"));
        Assert.True(droppedTheLinksOfTheCopy.Succeeded, droppedTheLinksOfTheCopy.Message);

        await headquartersPage.FollowAnEntryAsync();

        Assert.True(headquartersPage.LastJourney!.ReachedHeadquarters, headquartersPage.JourneyStateText);
        Assert.Equal(headquartersPage.LastJourney.EntriesBefore.GetValueOrDefault() + 1, headquartersPage.LastJourney.EntriesAfter);

        ActivityDatabases databases = ActivityDatabases.Of(thisCopy.RecognizedCopy, thisCopy.Catalog)!;
        await using EventsPageViewModel eventsPage = new EventsPageViewModel(engineOfStore, () => databases, record, new Random(SEED), headquarters, storePassword);
        await eventsPage.PageShownAsync();
        await eventsPage.PageLeftAsync();

        Assert.True(eventsPage.HasHeadquarters);
        EventFlow entries = eventsPage.Flows.Single(flow => flow.EventName == TwoServersStatements.ENTRY_CONFIRMED);
        Assert.Equal(TwoServersStatements.ENTRIES_LINK, entries.LinkName);
        Assert.Equal(EventsBetweenServers.RECEIVED_IN, entries.ReceivedIn);
        Assert.Equal(HeadquartersLink.CONNECTED, entries.LinkStatus);
        Assert.Contains(eventsPage.LogEntries, entry => entry.LoggedIn == SampleDatabaseNames.HEADQUARTERS);
        Assert.Equal(2, eventsPage.AlertStatements.Count);
        Assert.Equal("Listening on both servers while this screen is shown.", eventsPage.AlertsListeningText);
        Assert.All(statementsThatRan.Where(outcome => !outcome.Statement.Sql.Contains("DROP EVENT LINK", StringComparison.Ordinal)),
            outcome => Assert.True(outcome.Succeeded, outcome.Statement.Sql + Environment.NewLine + outcome.Message));
        Assert.All(statementsThatRan, outcome => Assert.DoesNotContain(EditionDatabasePlans.STORE_PASSWORD_OF_PLEAMAR, outcome.Statement.Sql + outcome.Message));
    }

    private async Task<IReadOnlyList<StatementOutcome>> RestoreTheCopyOnTheServerOfStoreOnceAsync()
    {
        await RestoreOnce.WaitAsync();
        try
        {
            if (RestoreOutcomesOfThisRun is null)
            {
                await using OpenedEngine engine = await TestServer.OfStore.ConnectTrustingItsCertificateAsync();
                foreach (string databaseName in new[] { SampleDatabaseNames.STORE, SampleDatabaseNames.WAREHOUSE })
                {
                    StatementOutcome dropped = await StatementRunner.RunShownAsync(engine.Databases, CopyStatements.Drop(databaseName));
                    Assert.True(dropped.Succeeded, dropped.Message);
                }
                List<StatementOutcome> outcomes = [];
                CopyPageViewModel recordingPage = new CopyPageViewModel(engine, new ProgramDialogs(new FakeFileChooser(), new FakeConfirmationAsker()),
                    outcome =>
                    {
                        outcomes.Add(outcome);
                        return Task.CompletedTask;
                    }, () => Task.CompletedTask);
                await recordingPage.LoadAsync();
                recordingPage.ChooseCopyFilesFrom(copy.FilesForThisProgram);
                Assert.True(recordingPage.RestoresOnTheServer);
                Assert.Equal(Path.GetDirectoryName(copy.FilesForThisProgram[0]), recordingPage.ServerFolderOfTheFiles);
                Assert.True(recordingPage.CanRestore);
                PlannedRestoreOfThisRun = recordingPage.PlannedStatements.ToList();
                await recordingPage.RestoreSelectedCopyAsync();
                RestoreOutcomesOfThisRun = outcomes;
            }
        }
        finally
        {
            RestoreOnce.Release();
        }
        return RestoreOutcomesOfThisRun;
    }

    private static async Task<ThisCopyPageViewModel> OpenThisCopyAsync(OpenedEngine engine)
    {
        ThisCopyPageViewModel thisCopy = new ThisCopyPageViewModel(engine);
        await thisCopy.LoadAsync();
        return thisCopy;
    }

    private static async Task<StorePasswordViewModel> GiveThePasswordAsync(OpenedEngine engine, ThisCopyPageViewModel thisCopy,
        List<StatementOutcome> statementsThatRan)
    {
        StorePasswordViewModel storePassword = new StorePasswordViewModel(engine, new StorePassword(), () => thisCopy.Catalog, outcome =>
        {
            statementsThatRan.Add(outcome);
            return Task.CompletedTask;
        }, () => Task.CompletedTask);
        storePassword.Refresh();
        storePassword.PasswordText = EditionDatabasePlans.STORE_PASSWORD_OF_PLEAMAR;
        await storePassword.GiveThePasswordAsync();
        Assert.True(storePassword.IsGiven);
        return storePassword;
    }

    private static async Task<ReceivedNotification?> WaitForAsync(Func<ReceivedNotification?> find)
    {
        DateTime giveUpAt = DateTime.UtcNow + NotificationPatience;
        ReceivedNotification? found = find();
        while (found is null && DateTime.UtcNow < giveUpAt)
        {
            await Task.Delay(200);
            found = find();
        }
        return found;
    }
}
