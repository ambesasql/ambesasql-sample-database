using System.Diagnostics;
using AmbesaSql.Entities.Interfaces.SQL;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.ViewModels;

public sealed partial class ReadOnRequestViewModel(IAmbesaSqlDatabases engineDatabases, ShownStatement statement, Func<StatementOutcome, Task> statementRan)
    : ObservableObject
{
    private static readonly TimeSpan ElapsedTimeRefresh = TimeSpan.FromMilliseconds(500);
    private CancellationTokenSource? ReadCancellation;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRun))]
    private bool isRunning;

    [ObservableProperty]
    private string elapsedText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasResult))]
    private ReadAndItsRows? result;

    public ShownStatement Statement { get; } = statement;

    public bool CanRun => !IsRunning;

    public bool HasResult => Result is not null;

    [RelayCommand]
    public async Task RunAsync()
    {
        if (!IsRunning)
        {
            IsRunning = true;
            ReadCancellation = new CancellationTokenSource();
            Stopwatch readTime = Stopwatch.StartNew();
            Task showingElapsedTime = ShowElapsedTimeWhileRunningAsync(readTime);
            StatementOutcome outcome = await StatementRunner.RunShownAsync(engineDatabases, Statement, ReadCancellation.Token);
            IsRunning = false;
            await showingElapsedTime;
            ReadCancellation.Dispose();
            ReadCancellation = null;
            ElapsedText = outcome.Cancelled ? $"Cancelled after {TextOf(readTime.Elapsed)}." : $"Took {TextOf(readTime.Elapsed)}.";
            Result = new ReadAndItsRows(outcome);
            await statementRan(outcome);
        }
    }

    [RelayCommand]
    public void Cancel()
    {
        ReadCancellation?.Cancel();
    }

    private async Task ShowElapsedTimeWhileRunningAsync(Stopwatch readTime)
    {
        while (IsRunning)
        {
            ElapsedText = $"Running for {TextOf(readTime.Elapsed)}...";
            await Task.Delay(ElapsedTimeRefresh);
        }
    }

    private static string TextOf(TimeSpan elapsed)
    {
        string text = elapsed.TotalMinutes >= 1 ? elapsed.ToString(@"m\:ss") + " min" : elapsed.TotalSeconds.ToString("0.0") + " s";
        return text;
    }
}
