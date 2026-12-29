using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using DrUalcman.SampleDatabase.Generator.Building;
using DrUalcman.SampleDatabase.Generator.Schema;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Dialogs;
using DrUalcman.SampleDatabase.Showcase.Encryption;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.Statements;
using DrUalcman.SampleDatabase.Showcase.ViewModels;
using DrUalcman.SampleDatabase.Showcase.Views;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

[Collection(PleamarCopyCollection.NAME)]
public sealed class SiteScreenshotsTests(PleamarCopyFiles copy)
{
    private const double SCREENSHOT_WIDTH = 1280;
    private const double SCREENSHOT_HEIGHT = 860;
    private const string FOLDER_OF_THE_DOWNLOADED_FILES = "DrUalcman Downloads";
    private const string FOLDER_OF_THE_DATABASES = "DrUalcman Sample Database";
    private static readonly TimeSpan NotificationPatience = TimeSpan.FromSeconds(60);

    [FactThatTakesScreenshots]
    public async Task The_screens_of_the_program_with_the_copy_of_Pleamar_are_written_as_the_images_of_the_site()
    {
        string screenshotsFolder = ScreenshotsFolder();
        string downloadsFolder = NewNeutralFolder(FOLDER_OF_THE_DOWNLOADED_FILES);
        string databasesFolder = NewNeutralFolder(FOLDER_OF_THE_DATABASES);
        try
        {
            IReadOnlyList<string> downloadedFiles = CopyTheFilesTo(copy.FilesForThisProgram, downloadsFolder);
            await using ProgramUnderTest program = ProgramUnderTest.Start(copy.LicenseFile);
            HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(HeadlessApplication));
            try
            {
                await session.Dispatch(async () =>
                {
                    OpenedEngine engineOfTheProgram = new OpenedEngine(program.Engine.Mode, program.Engine.Databases, program.Engine.Description, null,
                        program.Engine.StorageOfTheEmbeddedEngine);
                    MainWindowViewModel mainWindowViewModel = new MainWindowViewModel(program.Dialogs, _ => engineOfTheProgram);
                    MainWindow mainWindow = new MainWindow { DataContext = mainWindowViewModel, Width = SCREENSHOT_WIDTH, Height = SCREENSHOT_HEIGHT };
                    mainWindow.Show();
                    SaveScreenshot(mainWindow, screenshotsFolder, "start.png");

                    StartViewModel startPage = Assert.IsType<StartViewModel>(mainWindowViewModel.CurrentPage);
                    await startPage.UseTheEngineInThisProgramCommand.ExecuteAsync(null);
                    CopyPageViewModel restorePage = Assert.IsType<CopyPageViewModel>(mainWindowViewModel.CurrentPage);
                    restorePage.DatabaseFolder = databasesFolder;
                    await restorePage.LoadAsync();
                    Assert.False(restorePage.HasUnregisteredDatabases);
                    restorePage.ChooseCopyFilesFrom(downloadedFiles);
                    SaveScreenshot(mainWindow, screenshotsFolder, "restore-a-copy.png");

                    await restorePage.RestoreCommand.ExecuteAsync(null);
                    ThisCopyPageViewModel thisCopy = Assert.IsType<ThisCopyPageViewModel>(mainWindowViewModel.CurrentPage);
                    Assert.True(thisCopy.IsSampleCopy, thisCopy.RecognizedCopy.HowItWasRecognized);
                    mainWindowViewModel.StorePassword!.PasswordText = EditionDatabasePlans.STORE_PASSWORD_OF_PLEAMAR;
                    await mainWindowViewModel.StorePassword.GiveThePasswordAsync();
                    SaveScreenshot(mainWindow, screenshotsFolder, "this-copy.png");

                    LiveActivityPageViewModel liveActivity = await ShowPageAsync<LiveActivityPageViewModel>(mainWindowViewModel, LiveActivityPageViewModel.PAGE_TITLE);
                    foreach (SimulatorAction action in new[] { SimulatorAction.Order, SimulatorAction.Order, SimulatorAction.FlaggedReview,
                                 SimulatorAction.SaleBelowTheMinimum, SimulatorAction.Order })
                    {
                        Assert.True((await liveActivity.RunSimulatorActionAsync(action))!.Succeeded);
                    }
                    ReceivedNotification? lastOrder = await WaitForTheLastOrderAsync(liveActivity);
                    Assert.NotNull(lastOrder);
                    liveActivity.SelectedNotification = lastOrder;
                    await liveActivity.ShowWhatJustHappenedAsync(lastOrder);
                    SaveScreenshot(mainWindow, screenshotsFolder, "live-activity.png");

                    SalesReadsPageViewModel reads = await ShowPageAsync<SalesReadsPageViewModel>(mainWindowViewModel, SalesReadsPageViewModel.PAGE_TITLE);
                    await reads.Reads[0].RunAsync();
                    Assert.True(reads.Reads[0].Result!.Outcome.Succeeded, reads.Reads[0].Result!.Outcome.Message);
                    SaveScreenshot(mainWindow, screenshotsFolder, "a-few-reads.png");

                    JobsPageViewModel jobs = await ShowPageAsync<JobsPageViewModel>(mainWindowViewModel, JobsPageViewModel.PAGE_TITLE);
                    jobs.SelectedJob = jobs.Jobs.First();
                    await jobs.SelectedJobShown;
                    SaveScreenshot(mainWindow, screenshotsFolder, "jobs.png");

                    EventsPageViewModel events = await ShowPageAsync<EventsPageViewModel>(mainWindowViewModel, EventsPageViewModel.PAGE_TITLE);
                    await events.FollowAnOrderAsync();
                    await events.ShipTheOrderAsync();
                    SaveScreenshot(mainWindow, screenshotsFolder, "events.png");

                    RowExpiryPageViewModel rowExpiry = await ShowPageAsync<RowExpiryPageViewModel>(mainWindowViewModel, RowExpiryPageViewModel.PAGE_TITLE);
                    rowExpiry.SelectedTable = rowExpiry.Tables.First();
                    await rowExpiry.SelectedTableShown;
                    SaveScreenshot(mainWindow, screenshotsFolder, "row-expiry.png");

                    EncryptedTablesPageViewModel encryptedTables =
                        await ShowPageAsync<EncryptedTablesPageViewModel>(mainWindowViewModel, EncryptedTablesPageViewModel.PAGE_TITLE);
                    encryptedTables.SelectedTable = encryptedTables.Tables.First(table => table.Name == EncryptionStatements.PAYROLLS);
                    await encryptedTables.SelectedTableShown;
                    Assert.True(encryptedTables.TableRead!.Outcome.Succeeded, encryptedTables.TableRead.Outcome.Message);
                    SaveScreenshot(mainWindow, screenshotsFolder, "encrypted-tables.png");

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
            }
        }
        finally
        {
            FolderRemover.RemoveIfExists(downloadsFolder);
            FolderRemover.RemoveIfExists(databasesFolder);
        }
    }

    [FactThatTakesScreenshots(needsTheTwoServers: true)]
    public async Task The_screen_of_Headquarters_with_the_two_servers_is_written_as_an_image_of_the_site()
    {
        string screenshotsFolder = ScreenshotsFolder();
        string downloadsFolder = NewNeutralFolder(FOLDER_OF_THE_DOWNLOADED_FILES);
        try
        {
            IReadOnlyList<string> downloadedFiles = CopyTheFilesTo(copy.Files, downloadsFolder);
            string headquartersFile = downloadedFiles.Single(file => SampleCopyFileName.Parse(file)?.DatabaseName == SampleDatabaseNames.HEADQUARTERS);
            List<string> filesOfStore = downloadedFiles.Where(file => file != headquartersFile).ToList();
            TestServer serverOfHeadquarters = TestServer.OfHeadquarters;
            await using (OpenedEngine dominusOfHeadquarters = await serverOfHeadquarters.ConnectTrustingItsCertificateAsync())
            {
                StatementOutcome dropped = await StatementRunner.RunShownAsync(dominusOfHeadquarters.Databases, CopyStatements.Drop(SampleDatabaseNames.HEADQUARTERS));
                Assert.True(dropped.Succeeded, dropped.Message);
            }
            OpenedEngine engineOfStore = await TestServer.OfStore.ConnectTrustingItsCertificateAsync();
            FakeConfirmationAsker confirmationAsker = new FakeConfirmationAsker();
            ProgramDialogs dialogs = new ProgramDialogs(new FakeFileChooser(), confirmationAsker);
            HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(HeadlessApplication));
            try
            {
                await session.Dispatch(async () =>
                {
                    MainWindowViewModel mainWindowViewModel = new MainWindowViewModel(dialogs, _ => engineOfStore);
                    MainWindow mainWindow = new MainWindow { DataContext = mainWindowViewModel, Width = SCREENSHOT_WIDTH, Height = SCREENSHOT_HEIGHT };
                    mainWindow.Show();
                    await mainWindowViewModel.OpenEngineAsync(engineOfStore);
                    CopyPageViewModel restorePage = mainWindowViewModel.RestorePage!;
                    restorePage.ChooseCopyFilesFrom(filesOfStore);
                    await restorePage.RestoreSelectedCopyAsync();
                    Assert.True(mainWindowViewModel.ThisCopyPage!.IsSampleCopy, mainWindowViewModel.ThisCopyPage.RecognizedCopy.HowItWasRecognized);
                    mainWindowViewModel.StorePassword!.PasswordText = EditionDatabasePlans.STORE_PASSWORD_OF_PLEAMAR;
                    await mainWindowViewModel.StorePassword.GiveThePasswordAsync();

                    HeadquartersPageViewModel headquartersPage =
                        await ShowPageAsync<HeadquartersPageViewModel>(mainWindowViewModel, HeadquartersPageViewModel.PAGE_TITLE);
                    serverOfHeadquarters.WriteIn(headquartersPage.Server, ConnectedServer.ADMIN_USER, serverOfHeadquarters.DominusPassword);
                    await headquartersPage.Server.ConnectAsync();
                    if (headquartersPage.Server.AsksToTrustTheCertificate)
                    {
                        headquartersPage.Server.TrustTheCertificate();
                        headquartersPage.Server.Password = serverOfHeadquarters.DominusPassword;
                        await headquartersPage.Server.ConnectAsync();
                    }
                    Assert.True(headquartersPage.IsConnected, headquartersPage.Server.FailureMessage);
                    headquartersPage.ChooseTheFileOfHeadquarters(headquartersFile);
                    await headquartersPage.RestoreHeadquartersAsync();
                    Assert.True(headquartersPage.HasHeadquarters, headquartersPage.HeadquartersText + " " + headquartersPage.RestoreText);
                    await headquartersPage.GiveTheEventsToHeadquartersAsync();
                    await headquartersPage.CreateTheLinksAgainAsync();
                    await headquartersPage.FollowAnEntryAsync();
                    Assert.True(headquartersPage.LastJourney!.ReachedHeadquarters, headquartersPage.JourneyStateText);
                    SaveScreenshot(mainWindow, screenshotsFolder, "headquarters.png");

                    await mainWindowViewModel.DisposeAsync();
                    mainWindow.Close();
                    return true;
                }, CancellationToken.None);
            }
            finally
            {
                await Task.Run(session.Dispose);
            }
        }
        finally
        {
            FolderRemover.RemoveIfExists(downloadsFolder);
        }
    }

    private static string ScreenshotsFolder()
    {
        string screenshotsFolder = Environment.GetEnvironmentVariable(FactThatTakesScreenshotsAttribute.SCREENSHOTS_FOLDER_VARIABLE)!;
        Directory.CreateDirectory(screenshotsFolder);
        return screenshotsFolder;
    }

    private static string NewNeutralFolder(string folderName)
    {
        string folder = Path.Combine(Path.GetPathRoot(Environment.SystemDirectory)!, folderName);
        if (Directory.Exists(folder))
        {
            throw new InvalidOperationException($"{folder} already exists: the screenshots use it so that no folder of the user shows, and remove it at the end.");
        }
        Directory.CreateDirectory(folder);
        return folder;
    }

    private static IReadOnlyList<string> CopyTheFilesTo(IEnumerable<string> files, string folder)
    {
        List<string> copiedFiles = [];
        foreach (string file in files)
        {
            string copiedFile = Path.Combine(folder, Path.GetFileName(file));
            File.Copy(file, copiedFile);
            copiedFiles.Add(copiedFile);
        }
        return copiedFiles;
    }

    private static async Task<TPage> ShowPageAsync<TPage>(MainWindowViewModel mainWindowViewModel, string pageTitle)
    {
        mainWindowViewModel.SelectedPage = mainWindowViewModel.Pages.First(page => page.Title == pageTitle);
        await mainWindowViewModel.PageChange;
        TPage page = Assert.IsType<TPage>(mainWindowViewModel.CurrentPage);
        return page;
    }

    private static async Task<ReceivedNotification?> WaitForTheLastOrderAsync(LiveActivityPageViewModel liveActivity)
    {
        DateTime giveUpAt = DateTime.UtcNow + NotificationPatience;
        ReceivedNotification? lastOrder = null;
        while (lastOrder is null && DateTime.UtcNow < giveUpAt)
        {
            IReadOnlyList<ReceivedNotification> received = liveActivity.NotificationsReceived();
            bool everyChannelArrived = received.Count(notification => notification.Channel == ActivityChannels.ORDER_PLACED) >= 3
                && received.Any(notification => notification.Channel == ActivityChannels.REVIEW_FLAGGED)
                && received.Any(notification => notification.Channel == ActivityChannels.LOW_STOCK);
            if (everyChannelArrived)
            {
                lastOrder = received.First(notification => notification.Channel == ActivityChannels.ORDER_PLACED);
            }
            else
            {
                await Task.Delay(200);
            }
        }
        return lastOrder;
    }

    private static void SaveScreenshot(MainWindow mainWindow, string screenshotsFolder, string fileName)
    {
        Dispatcher.UIThread.RunJobs();
        WriteableBitmap? frame = mainWindow.CaptureRenderedFrame();
        Assert.NotNull(frame);
        frame.Save(Path.Combine(screenshotsFolder, fileName), new PngBitmapEncoderOptions());
    }
}
