using Avalonia.Headless;
using Avalonia.Logging;
using Avalonia.Threading;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.ViewModels;
using DrUalcman.SampleDatabase.Showcase.Views;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

[Collection(CommunityCopyCollection.NAME)]
public sealed class MainWindowTests(CommunityCopyFiles copy)
{
    [Fact]
    public async Task The_window_starts_choosing_the_engine_and_shows_the_restored_copy_with_its_license_without_warnings_of_Avalonia()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start();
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
                Dispatcher.UIThread.RunJobs();
                StartViewModel startPage = Assert.IsType<StartViewModel>(mainWindowViewModel.CurrentPage);
                Assert.Equal(MainWindowViewModel.WINDOW_TITLE, mainWindow.Title);

                await startPage.UseTheEngineInThisProgramCommand.ExecuteAsync(null);
                CopyPageViewModel copyPage = Assert.IsType<CopyPageViewModel>(mainWindowViewModel.CurrentPage);
                copyPage.DatabaseFolder = program.DatabaseFolder;
                copyPage.ChooseCopyFilesFrom(copy.Files);
                await copyPage.RestoreCommand.ExecuteAsync(null);
                Dispatcher.UIThread.RunJobs();

                Assert.True(copyPage.HasRestoredCopy);
                ThisCopyPageViewModel thisCopy = Assert.IsType<ThisCopyPageViewModel>(mainWindowViewModel.CurrentPage);
                Assert.True(thisCopy.IsSampleCopy);
                Assert.Single(mainWindowViewModel.StatementsThatRan);
                Assert.Contains("COMMUNITY", mainWindowViewModel.LicenseBar!.LicenseSummary);

                mainWindowViewModel.SelectedPage = mainWindowViewModel.Pages.First(page => page.Title == LiveActivityPageViewModel.PAGE_TITLE);
                await mainWindowViewModel.PageChange;
                LiveActivityPageViewModel liveActivity = Assert.IsType<LiveActivityPageViewModel>(mainWindowViewModel.CurrentPage);
                Assert.True(liveActivity.IsListening);
                Assert.True((await liveActivity.RunSimulatorActionAsync(SimulatorAction.Order))!.Succeeded);
                DateTime giveUpAt = DateTime.UtcNow.AddSeconds(30);
                while (liveActivity.Notifications.Count == 0 && DateTime.UtcNow < giveUpAt)
                {
                    await Task.Delay(100);
                }
                liveActivity.SelectedNotification = Assert.Single(liveActivity.Notifications);
                await liveActivity.ShowWhatJustHappenedAsync(liveActivity.SelectedNotification);
                Dispatcher.UIThread.RunJobs();

                mainWindowViewModel.SelectedPage = mainWindowViewModel.Pages.First(page => page.Title == SalesReadsPageViewModel.PAGE_TITLE);
                await mainWindowViewModel.PageChange;
                Assert.False(liveActivity.IsListening);
                SalesReadsPageViewModel reads = Assert.IsType<SalesReadsPageViewModel>(mainWindowViewModel.CurrentPage);
                await reads.Reads[0].RunAsync();
                Assert.True(reads.Reads[0].Result!.Outcome.Succeeded);
                Dispatcher.UIThread.RunJobs();
                Assert.DoesNotContain(mainWindowViewModel.StatementsThatRan, outcome => !outcome.Succeeded || outcome.HasWarning);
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
}
