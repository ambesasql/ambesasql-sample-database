using System.Collections.ObjectModel;
using AmbesaSql.Entities.Sql;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.ViewModels;

public sealed partial class LiveActivityPageViewModel(OpenedEngine engine, Func<ActivityDatabases?> databasesOfTheCopy,
    Func<StatementOutcome, Task> statementRan, Func<Task> showRestorePage, Random random, StorePasswordViewModel? storePassword = null)
    : ObservableObject, IPageThatKnowsWhenItIsShown, IAsyncDisposable
{
    public const string PAGE_TITLE = "Live activity";
    public const int MAX_NOTIFICATIONS_SHOWN = 500;
    public const string WRITES_STAY_TEXT =
        "What the simulator writes stays in this copy: it is not an example with ROLLBACK, so you see the engine work. To have the copy as it " +
        "was downloaded, restore it again.";
    public const string NO_COPY_TEXT = "Restore a copy of the sample database to see its activity.";
    public const string CONNECTION_ENDED_TEXT =
        "The session stopped listening, because its connection ended: {0} This program never connects again by itself: «Listen again» opens a " +
        "new session and listens again.";

    private readonly Lock NotificationsLock = new Lock();
    private LiveActivityListener? Listener;
    private OrderSimulator? Simulator;
    private CancellationTokenSource? SimulatorStop;
    private Task SimulatorRunning = Task.CompletedTask;
    private int SimulatorStep;

    [ObservableProperty]
    private string listeningText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanStartSimulator))]
    private bool isListening;

    [ObservableProperty]
    private bool canListenAgain;

    [ObservableProperty]
    private SimulatorPace selectedPace = SimulatorPace.All[0];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanStartSimulator))]
    private bool isSimulating;

    [ObservableProperty]
    private string simulatorText = string.Empty;

    [ObservableProperty]
    private string lowStockText = string.Empty;

    [ObservableProperty]
    private ReceivedNotification? selectedNotification;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWhatJustHappened))]
    private WhatJustHappened? whatJustHappened;

    public IReadOnlyList<SimulatorPace> Paces => SimulatorPace.All;

    public StorePasswordViewModel? StorePassword => storePassword;

    public string WritesStayText => WRITES_STAY_TEXT;

    public bool CanStartSimulator => Simulator is not null && !IsSimulating;

    public bool HasWhatJustHappened => WhatJustHappened is not null;

    public int OrdersPlaced { get; private set; }

    public ObservableCollection<ReceivedNotification> Notifications { get; } = [];

    public ObservableCollection<ShownStatement> ListenStatements { get; } = [];

    public IReadOnlyList<ReceivedNotification> NotificationsReceived()
    {
        List<ReceivedNotification> notificationsReceived;
        lock (NotificationsLock)
        {
            notificationsReceived = Notifications.ToList();
        }
        return notificationsReceived;
    }

    public async Task PageShownAsync()
    {
        await StartListeningAsync();
    }

    public async Task PageLeftAsync()
    {
        await StopAsync();
    }

    [RelayCommand]
    public async Task ListenAgainAsync()
    {
        await StartListeningAsync();
    }

    public async Task StartListeningAsync()
    {
        await StopAsync();
        CanListenAgain = false;
        ActivityDatabases? databases = databasesOfTheCopy();
        if (databases is null)
        {
            ListeningText = NO_COPY_TEXT;
            ListenStatements.Clear();
        }
        else
        {
            Simulator = new OrderSimulator(engine.Databases, databases, random);
            OnPropertyChanged(nameof(CanStartSimulator));
            LowStockText = databases.HasWarehouse ? StockMovementExplanation.For(databases.Edition) : "Warehouse is not restored: low_stock never arrives.";
            storePassword?.Refresh();
            bool givesThePasswordOfStore = storePassword is not null && storePassword.IsGiven;
            IReadOnlyList<ShownStatement> listenStatements = ActivityStatements.Listen(databases, givesThePasswordOfStore);
            ListenStatements.Clear();
            foreach (ShownStatement listenStatement in listenStatements)
            {
                ListenStatements.Add(listenStatement);
            }
            LiveActivityListener listener = new LiveActivityListener(engine.Databases);
            Listener = listener;
            IReadOnlyList<StatementOutcome> outcomes = await listener.ListenAsync(listenStatements,
                givesThePasswordOfStore ? storePassword!.Password.Parameters : null);
            foreach (StatementOutcome outcome in outcomes)
            {
                await statementRan(outcome);
            }
            IsListening = outcomes.Any(outcome => outcome.Succeeded);
            ListeningText = outcomes.All(outcome => outcome.Succeeded)
                ? "Listening on a session of its own, which ends when you leave this screen. Every notification is added on top as it arrives."
                : "The engine did not accept all of it: " + string.Join(" ", outcomes.Where(outcome => !outcome.Succeeded).Select(outcome => outcome.Message));
            if (IsListening)
            {
                listener.StartReading(Receive, EndedByItself);
            }
        }
    }

    public async Task StopAsync()
    {
        await StopSimulatorAsync();
        if (Listener is not null)
        {
            LiveActivityListener listener = Listener;
            Listener = null;
            StatementOutcome? unlistenOutcome = await listener.StopAsync();
            await listener.DisposeAsync();
            if (unlistenOutcome is not null)
            {
                await statementRan(unlistenOutcome);
            }
        }
        IsListening = false;
        Simulator = null;
        OnPropertyChanged(nameof(CanStartSimulator));
    }

    [RelayCommand]
    public void StartSimulator()
    {
        if (CanStartSimulator)
        {
            IsSimulating = true;
            SimulatorStop = new CancellationTokenSource();
            SimulatorRunning = RunTheSimulatorAsync(SimulatorStop.Token);
        }
    }

    [RelayCommand]
    public async Task StopSimulatorAsync()
    {
        if (SimulatorStop is not null)
        {
            await SimulatorStop.CancelAsync();
            await SimulatorRunning;
            SimulatorStop.Dispose();
            SimulatorStop = null;
        }
        IsSimulating = false;
    }

    public async Task<SimulatorActionResult?> RunSimulatorActionAsync(SimulatorAction action)
    {
        SimulatorActionResult? result = null;
        if (Simulator is not null)
        {
            result = await Simulator.RunAsync(action);
            foreach (StatementOutcome outcome in result.Outcomes)
            {
                await statementRan(outcome);
            }
            if (result.Succeeded && action != SimulatorAction.FlaggedReview)
            {
                OrdersPlaced++;
            }
            SimulatorText = result.Succeeded ? result.WhatItDid : "It could not: " + result.WhatItDid;
        }
        return result;
    }

    public async Task ShowWhatJustHappenedAsync(ReceivedNotification notification)
    {
        ActivityDatabases? databases = databasesOfTheCopy();
        if (databases is not null)
        {
            WhatJustHappened = await WhatJustHappenedReader.ReadAsync(engine.Databases, databases, notification);
        }
    }

    [RelayCommand]
    private async Task RestoreTheCopyAgainAsync()
    {
        await showRestorePage();
    }

    partial void OnSelectedNotificationChanged(ReceivedNotification? value)
    {
        if (value is not null)
        {
            _ = ShowWhatJustHappenedAsync(value);
        }
    }

    private async Task RunTheSimulatorAsync(CancellationToken stopping)
    {
        while (!stopping.IsCancellationRequested)
        {
            await RunSimulatorActionAsync(SimulatorSchedule.ActionAt(SimulatorStep));
            SimulatorStep++;
            await WaitForTheNextActionAsync(stopping);
        }
    }

    private async Task WaitForTheNextActionAsync(CancellationToken stopping)
    {
        try
        {
            await Task.Delay(SelectedPace.Interval, stopping);
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
        }
    }

    private void Receive(Notification notification)
    {
        ReceivedNotification receivedNotification = new ReceivedNotification(DateTimeOffset.Now, notification.Database, notification.Channel, notification.Payload,
            notification.Event);
        lock (NotificationsLock)
        {
            Notifications.Insert(0, receivedNotification);
            while (Notifications.Count > MAX_NOTIFICATIONS_SHOWN)
            {
                Notifications.RemoveAt(Notifications.Count - 1);
            }
        }
    }

    private void EndedByItself(string? endingError)
    {
        IsListening = false;
        CanListenAgain = true;
        ListeningText = endingError is null ? "The session stopped listening." : string.Format(CONNECTION_ENDED_TEXT, endingError);
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
    }
}
