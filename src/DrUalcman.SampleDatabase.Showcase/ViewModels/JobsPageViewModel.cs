using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.Jobs;
using DrUalcman.SampleDatabase.Showcase.Licensing;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.ViewModels;

public sealed partial class JobsPageViewModel(OpenedEngine engine, Func<ActivityDatabases?> databasesOfTheCopy, Func<StatementOutcome, Task> statementRan,
    Random random)
    : ObservableObject, IPageThatKnowsWhenItIsShown, IAsyncDisposable
{
    public const string PAGE_TITLE = "Jobs";
    public const string NEVER_BY_HAND_TEXT =
        "Jobs are never run by hand: there is no EXECUTE JOB nor RUN. When a job runs is in NEXT_RUN, and what it will do, in EXPLAIN JOB. " +
        "With the engine inside this program, the jobs only run while the program is open.";
    public const string NO_TAKE_STOCK_TEXT =
        "This copy has no TakeStock: from Marea the event OrderPlaced reserves the units of an order as soon as it is placed (the Events page).";
    public const string TAKE_STOCK_NOT_LICENSED_TEXT = "TakeStock does not run with the license running now: it needs AmbesaSQL® Remanso or its trial.";
    public const string EXPLAIN_FAILED_TEXT =
        "The engine could not explain this job: what it does is its body, below, from JOB_DEFINITION.";
    private static readonly TimeSpan CountdownRefresh = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan WaitBeforeReadingTheNewNextRun = TimeSpan.FromSeconds(5);

    private ActivityDatabases? PreparedFor;
    private CancellationTokenSource? CountdownStop;
    private Task CountdownRunning = Task.CompletedTask;
    private CancellationTokenSource? WatchStop;
    private DateTimeOffset? NextRunAlreadyRefreshed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(JobsSql))]
    private ShownStatement? jobsStatement;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasJobsFailure))]
    private string? jobsFailure;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotLicensedJobs))]
    private string notLicensedText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedJob), nameof(SelectedJobTitle), nameof(SelectedJobComment), nameof(SelectedJobDefinition),
        nameof(SelectedJobLastErrorText), nameof(HasSelectedJobLastError))]
    private ShowcaseJob? selectedJob;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RunsSql))]
    private ShownStatement? runsStatement;

    [ObservableProperty]
    private string runsText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ExplainSql))]
    private ShownStatement? explainStatement;

    [ObservableProperty]
    private string explainedPlan = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasExplainFailure))]
    private string? explainFailure;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTakeStock), nameof(CanWatchTakeStock))]
    private ShowcaseJob? takeStockJob;

    [ObservableProperty]
    private string countdownText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanWatchTakeStock))]
    private bool isWatching;

    [ObservableProperty]
    private string watchOrderText = string.Empty;

    [ObservableProperty]
    private string watchStateText = string.Empty;

    [ObservableProperty]
    private ReadOnRequestViewModel? betweenDatabasesRead;

    public string NeverByHandText => NEVER_BY_HAND_TEXT;

    public string ExplainFailedText => EXPLAIN_FAILED_TEXT;

    public bool HasJobsFailure => !string.IsNullOrEmpty(JobsFailure);

    public bool HasNotLicensedJobs => NotLicensedText.Length > 0;

    public bool HasSelectedJob => SelectedJob is not null;

    public string SelectedJobTitle => SelectedJob?.DatabaseAndName ?? string.Empty;

    public string SelectedJobComment => SelectedJob?.Comment ?? string.Empty;

    public string SelectedJobDefinition => SelectedJob?.Definition ?? string.Empty;

    public string SelectedJobLastErrorText => SelectedJob?.LastError is string lastError ? $"Its last error: {lastError}" : string.Empty;

    public bool HasSelectedJobLastError => SelectedJobLastErrorText.Length > 0;

    public string JobsSql => JobsStatement?.Sql ?? string.Empty;

    public string RunsSql => RunsStatement?.Sql ?? string.Empty;

    public string ExplainSql => ExplainStatement?.Sql ?? string.Empty;

    public bool HasExplainFailure => ExplainFailure is not null;

    public bool HasTakeStock => TakeStockJob is not null;

    public bool CanWatchTakeStock => TakeStockJob is not null && !TakeStockJob.IsNotLicensed && !IsWatching;

    public ObservableCollection<ShowcaseJob> Jobs { get; } = [];

    public ObservableCollection<JobRun> SelectedJobRuns { get; } = [];

    public Task SelectedJobShown { get; private set; } = Task.CompletedTask;

    public TakeStockWatchOutcome? LastWatch { get; private set; }

    public async Task PageShownAsync()
    {
        ActivityDatabases? databases = databasesOfTheCopy();
        if (databases is not null && databases != PreparedFor)
        {
            PreparedFor = databases;
            SelectedJob = null;
            BetweenDatabasesRead = databases.HasWarehouse
                ? new ReadOnRequestViewModel(engine.Databases, JobStatements.StockBelowTheMinimumWithItsProduct(databases), statementRan)
                : null;
        }
        if (PreparedFor is not null)
        {
            await RefreshJobsAsync();
            await StopCountdownAsync();
            CountdownStop = new CancellationTokenSource();
            CountdownRunning = KeepTheCountdownAsync(CountdownStop.Token);
        }
    }

    public async Task PageLeftAsync()
    {
        await StopCountdownAsync();
    }

    [RelayCommand]
    public async Task RefreshJobsAsync()
    {
        if (PreparedFor is ActivityDatabases databases)
        {
            List<string> databaseNames = [databases.StoreDatabase];
            if (databases.WarehouseDatabase is string warehouseDatabase && warehouseDatabase != databases.StoreDatabase)
            {
                databaseNames.Add(warehouseDatabase);
            }
            JobsRead read = await JobsReader.ReadJobsAsync(engine.Databases, databaseNames);
            await statementRan(read.Outcome);
            JobsStatement = read.Outcome.Statement;
            JobsFailure = read.Outcome.Succeeded ? null : read.Outcome.Message;
            string? selectedName = SelectedJob?.DatabaseAndName;
            Jobs.Clear();
            foreach (ShowcaseJob job in read.Jobs)
            {
                Jobs.Add(job);
            }
            TakeStockJob = read.Jobs.FirstOrDefault(job => job.IsTakeStock && job.Database == databases.StoreDatabase);
            NotLicensedText = read.Jobs.Any(job => job.IsNotLicensed)
                ? "The license running now does not run the jobs marked NOT LICENSED: AmbesaSQL® Remanso runs them, and its trial is at " +
                  EditionTrialLink.For(SampleCopyEdition.Remanso) + "."
                : string.Empty;
            ShowcaseJob? sameJob = selectedName is null ? null : read.Jobs.FirstOrDefault(job => job.DatabaseAndName == selectedName);
            if (sameJob is not null)
            {
                SelectedJob = sameJob;
            }
            RefreshCountdownText();
        }
    }

    partial void OnSelectedJobChanged(ShowcaseJob? value)
    {
        if (value is not null)
        {
            SelectedJobShown = ShowJobAsync(SelectedJobShown, value);
        }
    }

    private async Task ShowJobAsync(Task previousShow, ShowcaseJob job)
    {
        await previousShow;
        JobRunsRead runs = await JobsReader.ReadRunsAsync(engine.Databases, job.Database, job.Name);
        await statementRan(runs.Outcome);
        RunsStatement = runs.Outcome.Statement;
        SelectedJobRuns.Clear();
        foreach (JobRun run in runs.Runs)
        {
            SelectedJobRuns.Add(run);
        }
        RunsText = !runs.Outcome.Succeeded ? runs.Outcome.Message
            : runs.Runs.Count == 0 ? $"{job.Name} has not run yet in this copy: its first run is at {job.NextRunText}."
            : $"The last {runs.Runs.Count} runs of {job.Name}, newest first.";
        StatementOutcome explain = await StatementRunner.RunShownAsync(engine.Databases, JobStatements.Explain(job.Database, job.Name));
        await statementRan(explain);
        ExplainStatement = explain.Statement;
        ExplainedPlan = explain.Succeeded ? JsonRows.Indented(explain.RowsJson) : string.Empty;
        ExplainFailure = explain.Succeeded ? null : explain.Message;
    }

    [RelayCommand]
    public async Task WatchTakeStockAsync()
    {
        if (CanWatchTakeStock && PreparedFor is ActivityDatabases databases)
        {
            IsWatching = true;
            WatchStop = new CancellationTokenSource();
            TakeStockWatcher watcher = new TakeStockWatcher(engine.Databases, databases, random);
            WatchOrderText = "Placing an order...";
            WatchStateText = string.Empty;
            TakeStockOrder order = await watcher.PlaceOrderAsync(statementRan);
            WatchOrderText = order.Order.WhatItDid;
            if (order.Line is SimulatedOrderLine line)
            {
                await RefreshJobsAsync();
                DateTimeOffset giveUpAt = TakeStockWatcher.GiveUpAt(TakeStockJob?.NextRun, order.PlacedAt);
                WatchStateText = $"The stock of {line.Sku} in {ActivityStatements.MAIN_WAREHOUSE_CODE} is still {order.StockBefore}: TakeStock has not " +
                    $"taken these {line.Quantity} units yet. Waiting for its run at {TakeStockJob?.NextRunText}...";
                JobRunsRead? runs = await watcher.WaitForTheFirstRunAfterAsync(order.PlacedAt, giveUpAt, WatchStop.Token);
                JobRun? run = runs is null ? null : TakeStockWatcher.FirstRunAfter(runs.Runs, order.PlacedAt);
                long? stockAfter = null;
                if (runs is not null && run is not null)
                {
                    await statementRan(runs.Outcome);
                    stockAfter = await watcher.ReadStockAsync(line.Sku, statementRan);
                    WatchStateText = $"TakeStock ran at {run.StartedText}: {run.Result} in {run.TookText}, {run.RowsText} rows changed. The stock of " +
                        $"{line.Sku} in {ActivityStatements.MAIN_WAREHOUSE_CODE} went from {order.StockBefore} to {stockAfter}." +
                        (run.Succeeded ? string.Empty : $" Its error: {run.ErrorText}");
                    await RefreshJobsAsync();
                }
                else
                {
                    WatchStateText = WatchStop.IsCancellationRequested
                        ? "Stopped waiting."
                        : $"TakeStock did not run by {CatalogTime.LocalText(giveUpAt)}: its log, in the list above, says why.";
                }
                LastWatch = new TakeStockWatchOutcome(order, run, stockAfter);
            }
            WatchStop.Dispose();
            WatchStop = null;
            IsWatching = false;
        }
    }

    [RelayCommand]
    private void StopWatching()
    {
        WatchStop?.Cancel();
    }

    private async Task KeepTheCountdownAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            RefreshCountdownText();
            DateTimeOffset? nextRun = TakeStockJob?.NextRun;
            if (nextRun is DateTimeOffset next && DateTimeOffset.UtcNow > next + WaitBeforeReadingTheNewNextRun && NextRunAlreadyRefreshed != next && !IsWatching)
            {
                NextRunAlreadyRefreshed = next;
                await RefreshJobsAsync();
            }
            try
            {
                await Task.Delay(CountdownRefresh, cancellationToken);
            }
            catch (OperationCanceledException)
            {
            }
        }
    }

    private void RefreshCountdownText()
    {
        string text;
        if (TakeStockJob is null)
        {
            text = NO_TAKE_STOCK_TEXT;
        }
        else if (TakeStockJob.IsNotLicensed || TakeStockJob.NextRun is null)
        {
            text = TAKE_STOCK_NOT_LICENSED_TEXT;
        }
        else
        {
            TimeSpan untilTheNextRun = TakeStockJob.NextRun.Value - DateTimeOffset.UtcNow;
            text = untilTheNextRun > TimeSpan.Zero
                ? $"TakeStock runs every five minutes: the next run is at {TakeStockJob.NextRunText}, in {CatalogTime.DurationText(untilTheNextRun)}."
                : $"TakeStock is running now (its run of {TakeStockJob.NextRunText}).";
        }
        CountdownText = text;
    }

    private async Task StopCountdownAsync()
    {
        if (CountdownStop is not null)
        {
            CountdownStop.Cancel();
            await CountdownRunning;
            CountdownStop.Dispose();
            CountdownStop = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        WatchStop?.Cancel();
        await StopCountdownAsync();
    }
}
