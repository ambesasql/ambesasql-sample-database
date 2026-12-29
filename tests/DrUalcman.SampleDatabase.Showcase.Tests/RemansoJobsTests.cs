using System.Text.Json;
using Avalonia.Headless;
using Avalonia.Logging;
using Avalonia.Threading;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.Jobs;
using DrUalcman.SampleDatabase.Showcase.ViewModels;
using DrUalcman.SampleDatabase.Showcase.Views;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

public sealed class RemansoJobsTests(RemansoCopyFiles copy) : IClassFixture<RemansoCopyFiles>
{
    private const int SEED_OF_THE_SIMULATOR = 2026;
    private const string TAKE_STOCK_JOB = CommunityInsteadOfJobs.TAKE_STOCK_JOB;

    private static readonly string[] JobsOfTheModel =
    [
        "Store.AnswerBackInStock", "Store.CleanOldSessions", "Store.MonthlyClosing", "Store.NightlyBackup", "Store.SendSurveys",
        "Store.SundayFullBackup", "Store.SyncItems", "Store.TakeStock",
        "Warehouse.MorningReplenishment", "Warehouse.NightlyBackup", "Warehouse.SundayFullBackup"
    ];

    [FactWithLicense(RemansoCopyFiles.LICENSE_VARIABLE)]
    public async Task The_jobs_are_those_of_the_model_active_with_what_Community_does_instead_and_EXPLAIN_JOB_answers_for_each()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start(copy.LicenseFile);
        await using JobsPageViewModel jobsPage = await OpenJobsPageAsync(program);

        Assert.Equal(JobsOfTheModel, jobsPage.Jobs.Select(job => job.DatabaseAndName));
        Assert.All(jobsPage.Jobs, job => Assert.Equal("ACTIVE", job.Status));
        Assert.All(jobsPage.Jobs, job => Assert.NotNull(job.NextRun));
        Assert.All(jobsPage.Jobs, job => Assert.StartsWith("Community: ", job.WhatCommunityDid));
        Assert.False(jobsPage.HasNotLicensedJobs);
        Assert.True(jobsPage.CanWatchTakeStock);
        Assert.Contains("TakeStock runs every five minutes", jobsPage.CountdownText);
        foreach (ShowcaseJob job in jobsPage.Jobs.ToList())
        {
            jobsPage.SelectedJob = job;
            await jobsPage.SelectedJobShown;
            Assert.Equal($"USE {job.Database};{Environment.NewLine}EXPLAIN JOB {job.Name};", jobsPage.ExplainStatement!.Sql);
            Assert.False(jobsPage.HasExplainFailure, $"{job.DatabaseAndName}: {jobsPage.ExplainFailure}");
            Assert.Contains("\"NextRuns\"", jobsPage.ExplainedPlan);
        }
        Assert.Contains("UPDATE Warehouse.Stock", jobsPage.Jobs.Single(job => job.Name == TAKE_STOCK_JOB).Definition);
        Assert.All(program.StatementsThatRan,
            outcome => Assert.True(outcome.Succeeded && !outcome.HasWarning, outcome.Statement.Sql + Environment.NewLine + outcome.Message));
    }

    [FactWithLicense(RemansoCopyFiles.LICENSE_VARIABLE)]
    public async Task An_order_of_the_simulator_is_taken_from_the_stock_of_Warehouse_by_the_next_run_of_TakeStock()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start(copy.LicenseFile);
        await using JobsPageViewModel jobsPage = await OpenJobsPageAsync(program);
        await jobsPage.PageLeftAsync();

        await jobsPage.WatchTakeStockAsync();

        TakeStockWatchOutcome watch = Assert.IsType<TakeStockWatchOutcome>(jobsPage.LastWatch);
        Assert.True(watch.Order.Order.Succeeded, watch.Order.Order.WhatItDid);
        Assert.NotNull(watch.Run);
        Assert.Equal(JobRun.OK_RESULT, watch.Run.Result);
        Assert.True(watch.TookTheStock, jobsPage.WatchStateText);
        Assert.Contains("went from", jobsPage.WatchStateText);
        Assert.All(program.StatementsThatRan, outcome => Assert.True(outcome.Succeeded && !outcome.HasWarning,
            outcome.Statement.Sql + Environment.NewLine + outcome.Message));
    }

    [FactWithLicense(RemansoCopyFiles.LICENSE_VARIABLE)]
    public async Task The_read_with_database_table_gives_the_stock_below_its_minimum_with_the_product_of_Store()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start(copy.LicenseFile);
        await using JobsPageViewModel jobsPage = await OpenJobsPageAsync(program);

        ReadOnRequestViewModel read = Assert.IsType<ReadOnRequestViewModel>(jobsPage.BetweenDatabasesRead);
        await read.RunAsync();

        Assert.True(read.Result!.Outcome.Succeeded, read.Result.Outcome.Message);
        Assert.False(read.Result.Outcome.HasWarning, read.Result.Outcome.Message);
        Assert.Contains("JOIN Warehouse.Stock s", read.Statement.Sql);
        IReadOnlyList<JsonElement> rows = JsonRows.Of(read.Result.Outcome.RowsJson);
        Assert.NotEmpty(rows);
        Assert.All(rows, row => Assert.True(JsonRows.IntegerOf(row, "Quantity") < JsonRows.IntegerOf(row, "MinimumQuantity")));
        Assert.All(rows, row => Assert.False(string.IsNullOrEmpty(JsonRows.TextOf(row, "Product"))));
    }

    [FactWithLicense(RemansoCopyFiles.LICENSE_VARIABLE)]
    public async Task The_window_shows_the_page_Jobs_for_the_copy_of_Remanso_without_warnings_of_Avalonia()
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

                Assert.Contains(mainWindowViewModel.Pages, page => page.Title == JobsPageViewModel.PAGE_TITLE);
                mainWindowViewModel.SelectedPage = mainWindowViewModel.Pages.First(page => page.Title == JobsPageViewModel.PAGE_TITLE);
                await mainWindowViewModel.PageChange;
                JobsPageViewModel jobsPage = Assert.IsType<JobsPageViewModel>(mainWindowViewModel.CurrentPage);
                Dispatcher.UIThread.RunJobs();
                jobsPage.SelectedJob = jobsPage.Jobs.First(job => job.Name == TAKE_STOCK_JOB);
                await jobsPage.SelectedJobShown;
                Dispatcher.UIThread.RunJobs();
                jobsPage.SelectedJob = jobsPage.Jobs.First(job => job.Name == "MorningReplenishment");
                await jobsPage.SelectedJobShown;
                await jobsPage.BetweenDatabasesRead!.RunAsync();
                Dispatcher.UIThread.RunJobs();

                Assert.False(jobsPage.HasExplainFailure);
                mainWindowViewModel.SelectedPage = mainWindowViewModel.Pages.First(page => page.Title == MainWindowViewModel.THIS_COPY_PAGE_TITLE);
                await mainWindowViewModel.PageChange;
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

    private async Task<JobsPageViewModel> OpenJobsPageAsync(ProgramUnderTest program)
    {
        await program.RestoreAsync(copy.FilesForThisProgram);
        ThisCopyPageViewModel thisCopy = await program.OpenThisCopyPageAsync();
        ActivityDatabases databases = ActivityDatabases.Of(thisCopy.RecognizedCopy, thisCopy.Catalog)!;
        Assert.Equal(SampleCopyEdition.Remanso, databases.Edition);
        JobsPageViewModel jobsPage = new JobsPageViewModel(program.Engine, () => databases, program.RecordAsync, new Random(SEED_OF_THE_SIMULATOR));
        await jobsPage.PageShownAsync();
        return jobsPage;
    }
}
