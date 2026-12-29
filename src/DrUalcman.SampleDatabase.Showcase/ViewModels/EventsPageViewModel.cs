using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.Events;
using DrUalcman.SampleDatabase.Showcase.Licensing;
using DrUalcman.SampleDatabase.Showcase.Statements;
using DrUalcman.SampleDatabase.Showcase.TwoServers;
using AmbesaSql.Entities.Sql;

namespace DrUalcman.SampleDatabase.Showcase.ViewModels;

public sealed partial class EventsPageViewModel(OpenedEngine engine, Func<ActivityDatabases?> databasesOfTheCopy, Func<StatementOutcome, Task> statementRan,
    Random random, HeadquartersServer? headquarters = null, StorePasswordViewModel? storePassword = null)
    : ObservableObject, IPageThatKnowsWhenItIsShown, IAsyncDisposable
{
    public const string PAGE_TITLE = "Events";
    public const string WHAT_EVENTS_DO_TEXT =
        "From Marea, what crosses from Store to Warehouse and back travels as events: a trigger sends the event when its transaction commits, and the " +
        "link of the other database runs its logic with the rows of the event a moment later. Each database writes in its own log what it sent, " +
        "received and did. With the engine inside this program, the events only travel while the program is open.";
    public const string LISTEN_EVENT_TEXT =
        "An application can also receive the data of each event as it is sent, with LISTEN EVENT, without a link: Live activity listens to the five " +
        "events of the copy on its session, and shows their rows when you choose one.";
    public const string NO_WAREHOUSE_TEXT = "Warehouse is not restored: the events of Store have nowhere to go. Restore the copy again with its two files.";

    private ActivityDatabases? PreparedFor;
    private CancellationTokenSource? JourneyStop;
    private OrderJourneyFollower? Follower;
    private long? OrderBeingFollowed;
    private QueueAlertsListener? AlertsListener;
    private readonly Lock AlertsLock = new Lock();

    public const string ALERTS_TEXT =
        "With Headquarters on its server, both servers tell on event_alerts how their queues are, once for each change (WARNING, FULL, PAUSED, " +
        "DOWN, REFUSED, GONE, OK...). This screen listens on both while it is shown; on Store, LISTEN needs its password.";
    public const int MAX_ALERTS_SHOWN = 200;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasHeadquarters))]
    private bool showsHeadquarters;

    [ObservableProperty]
    private string alertsListeningText = string.Empty;

    public bool HasHeadquarters => ShowsHeadquarters;

    public string AlertsText => ALERTS_TEXT;

    public ObservableCollection<ReceivedNotification> Alerts { get; } = [];

    public ObservableCollection<ShownStatement> AlertStatements { get; } = [];

    public IReadOnlyList<ReceivedNotification> AlertsReceived()
    {
        List<ReceivedNotification> alertsReceived;
        lock (AlertsLock)
        {
            alertsReceived = Alerts.ToList();
        }
        return alertsReceived;
    }

    [ObservableProperty]
    private string flowsFailure = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotLicensedEvents))]
    private string notLicensedText = string.Empty;

    [ObservableProperty]
    private string logText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanFollowAnOrder), nameof(CanShipTheOrder))]
    private bool isFollowing;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanShipTheOrder))]
    private bool isReservedAndWaitingToShip;

    [ObservableProperty]
    private string journeyStateText = string.Empty;

    public string WhatEventsDoText => WHAT_EVENTS_DO_TEXT;

    public string ListenEventText => LISTEN_EVENT_TEXT;

    public bool HasNotLicensedEvents => NotLicensedText.Length > 0;

    public bool HasWarehouse => PreparedFor?.HasWarehouse == true;

    public string NoWarehouseText => NO_WAREHOUSE_TEXT;

    public bool CanFollowAnOrder => HasWarehouse && !HasNotLicensedEvents && !IsFollowing;

    public bool CanShipTheOrder => IsReservedAndWaitingToShip && !IsFollowing;

    public ObservableCollection<EventFlow> Flows { get; } = [];

    public ObservableCollection<ShownStatement> FlowStatements { get; } = [];

    public ObservableCollection<EventLogEntry> LogEntries { get; } = [];

    public ObservableCollection<ShownStatement> LogStatements { get; } = [];

    public ObservableCollection<OrderJourneyStep> JourneySteps { get; } = [];

    public OrderJourneyOutcome? LastJourney { get; private set; }

    public async Task PageShownAsync()
    {
        ActivityDatabases? databases = databasesOfTheCopy();
        if (databases is not null && databases != PreparedFor)
        {
            PreparedFor = databases;
            Follower = new OrderJourneyFollower(engine.Databases, databases, random);
            OrderBeingFollowed = null;
            IsReservedAndWaitingToShip = false;
            JourneySteps.Clear();
            JourneyStateText = string.Empty;
            OnPropertyChanged(nameof(HasWarehouse));
        }
        if (PreparedFor is not null)
        {
            await ReadAgainAsync();
            await ListenToTheAlertsAsync();
        }
    }

    public async Task PageLeftAsync()
    {
        JourneyStop?.Cancel();
        await StopListeningToTheAlertsAsync();
    }

    private async Task ListenToTheAlertsAsync()
    {
        await StopListeningToTheAlertsAsync();
        ShowsHeadquarters = headquarters?.IsReady == true && engine.IsOnAServer;
        if (ShowsHeadquarters && headquarters!.Engine is OpenedEngine serverOfHeadquarters)
        {
            storePassword?.Refresh();
            object? passwordOfStore = storePassword is not null && storePassword.IsGiven ? storePassword.Password.Parameters : null;
            QueueAlertsListener listener = new QueueAlertsListener();
            AlertsListener = listener;
            IReadOnlyList<StatementOutcome> outcomes = await listener.ListenAsync(engine, passwordOfStore, serverOfHeadquarters, ReceiveAlert);
            foreach (StatementOutcome outcome in outcomes)
            {
                await statementRan(outcome);
            }
            ReplaceAll(AlertStatements, outcomes.Select(outcome => outcome.Statement));
            AlertsListeningText = outcomes.All(outcome => outcome.Succeeded)
                ? "Listening on both servers while this screen is shown."
                : "Not all of it was accepted: " + string.Join(" ", outcomes.Where(outcome => !outcome.Succeeded).Select(outcome => outcome.Message));
        }
    }

    private async Task StopListeningToTheAlertsAsync()
    {
        if (AlertsListener is not null)
        {
            QueueAlertsListener listener = AlertsListener;
            AlertsListener = null;
            await listener.DisposeAsync();
        }
    }

    private void ReceiveAlert(Notification notification)
    {
        ReceivedNotification alert = new ReceivedNotification(DateTimeOffset.Now, notification.Database, notification.Channel, notification.Payload);
        lock (AlertsLock)
        {
            Alerts.Insert(0, alert);
            while (Alerts.Count > MAX_ALERTS_SHOWN)
            {
                Alerts.RemoveAt(Alerts.Count - 1);
            }
        }
    }

    [RelayCommand]
    public async Task ReadAgainAsync()
    {
        await ReadFlowsAsync();
        await ReadLogAsync();
    }

    private async Task ReadFlowsAsync()
    {
        if (PreparedFor is ActivityDatabases databases)
        {
            EventFlowsRead read = await EventsReader.ReadFlowsAsync(engine.Databases, DatabaseNamesOf(databases));
            IReadOnlyList<StatementOutcome> outcomes = read.Outcomes;
            IReadOnlyList<EventFlow> flows = read.Flows;
            if (headquarters?.IsReady == true && engine.IsOnAServer && headquarters.Engine is OpenedEngine serverOfHeadquarters)
            {
                StatementOutcome linksOfHeadquarters = await HeadquartersReader.ReadLinksAsync(serverOfHeadquarters.Databases);
                outcomes = [.. read.Outcomes, linksOfHeadquarters];
                flows = EventsBetweenServers.WithTheLinksOfHeadquarters(read.Flows, HeadquartersReader.LinksIn(linksOfHeadquarters));
            }
            foreach (StatementOutcome outcome in outcomes)
            {
                await statementRan(outcome);
            }
            ReplaceAll(FlowStatements, outcomes.Select(outcome => outcome.Statement));
            ReplaceAll(Flows, flows);
            FlowsFailure = string.Join(" ", outcomes.Where(outcome => !outcome.Succeeded).Select(outcome => outcome.Message));
            NotLicensedText = flows.Any(flow => flow.IsNotLicensed)
                ? "The license running now does not run the events and links marked NOT LICENSED: AmbesaSQL® Marea runs them, and its trial is at " +
                  EditionTrialLink.For(SampleCopyEdition.Marea) + "."
                : string.Empty;
            OnPropertyChanged(nameof(CanFollowAnOrder));
        }
    }

    private async Task ReadLogAsync()
    {
        if (PreparedFor is ActivityDatabases databases)
        {
            EventLogRead read = await EventsReader.ReadLogAsync(engine.Databases, DatabaseNamesOf(databases));
            if (headquarters?.IsReady == true && engine.IsOnAServer && headquarters.Engine is OpenedEngine serverOfHeadquarters)
            {
                EventLogRead logOfHeadquarters = await EventsReader.ReadLogAsync(serverOfHeadquarters.Databases, [SampleDatabaseNames.HEADQUARTERS]);
                read = new EventLogRead([.. read.Outcomes, .. logOfHeadquarters.Outcomes],
                    read.Entries.Concat(logOfHeadquarters.Entries).OrderByDescending(entry => entry.LoggedAt).ToList());
            }
            foreach (StatementOutcome outcome in read.Outcomes)
            {
                await statementRan(outcome);
            }
            ReplaceAll(LogStatements, read.Outcomes.Select(outcome => outcome.Statement));
            ReplaceAll(LogEntries, read.Entries);
            int failedEntries = read.Entries.Count(entry => entry.IsFailed);
            string failures = string.Join(" ", read.Outcomes.Where(outcome => !outcome.Succeeded).Select(outcome => outcome.Message));
            LogText = failures.Length > 0 ? failures
                : read.Entries.Count == 0 ? "The logs of the copy are empty: nothing has been sent since it was built, or they kept nothing older."
                : failedEntries == 0
                    ? $"The last entries of both logs in one list, newest first: {read.Entries.Count}, none FAILED. An event that was not processed says so with " +
                      "its word (DISCARDED, SKIPPED, WAITING...), with what to do in ERROR."
                    : $"The last entries of both logs in one list, newest first: {read.Entries.Count}, {failedEntries} FAILED: their error says why the logic " +
                      "of the link was undone.";
        }
    }

    [RelayCommand]
    public async Task FollowAnOrderAsync()
    {
        if (CanFollowAnOrder && Follower is not null)
        {
            IsFollowing = true;
            IsReservedAndWaitingToShip = false;
            JourneyStop = new CancellationTokenSource();
            JourneySteps.Clear();
            JourneyStateText = "Placing an order...";
            SimulatorActionResult order = await Follower.PlaceOrderAsync(statementRan);
            bool reserved = false;
            if (order.Succeeded && order.OrderNumber is long orderNumber)
            {
                OrderBeingFollowed = orderNumber;
                JourneySteps.Add(new OrderJourneyStep($"1. Store places the order {orderNumber}", DateTimeOffset.Now,
                    "The trigger Orders_send_placed sends OrderPlaced with its lines when the INSERT commits.", new ReadAndItsRows(order.Outcomes[^1])));
                JourneyStateText = $"Waiting for OrderPlaced to reach {Follower.Databases.WarehouseDatabase}...";
                StatementOutcome? reservation = await Follower.WaitForTheReservationAsync(orderNumber, JourneyStop.Token);
                if (reservation is not null)
                {
                    await statementRan(reservation);
                    reserved = reservation.Succeeded;
                    JourneySteps.Add(new OrderJourneyStep($"2. {Follower.Databases.WarehouseDatabase} reserves its units", DateTimeOffset.Now,
                        "The link ReserveStock ran with the rows of OrderPlaced: one reservation for each line, and the units taken from the stock of " +
                        $"{ActivityStatements.MAIN_WAREHOUSE_CODE}.", new ReadAndItsRows(reservation)));
                }
                IsReservedAndWaitingToShip = reserved;
                JourneyStateText = reserved ? "Reserved. Ship it from the warehouse to see the event come back."
                    : JourneyStop.IsCancellationRequested ? "Stopped waiting."
                    : $"The reservation did not arrive in {OrderJourneyFollower.EventPatience.TotalSeconds:0} seconds: the log below says why.";
                LastJourney = new OrderJourneyOutcome(orderNumber, reserved, false, false);
            }
            else
            {
                JourneyStateText = "It could not place the order: " + order.WhatItDid;
            }
            await EndTheStepAsync();
        }
    }

    [RelayCommand]
    public async Task ShipTheOrderAsync()
    {
        if (CanShipTheOrder && Follower is not null && OrderBeingFollowed is long orderNumber)
        {
            IsFollowing = true;
            IsReservedAndWaitingToShip = false;
            JourneyStop = new CancellationTokenSource();
            StatementOutcome shipment = await Follower.ShipAsync(orderNumber);
            await statementRan(shipment);
            JourneySteps.Add(new OrderJourneyStep($"3. {Follower.Databases.WarehouseDatabase} ships it", DateTimeOffset.Now,
                "The trigger Shipments_send_shipped sends OrderShipped, and Shipments_release_reservations releases its reservations.",
                new ReadAndItsRows(shipment)));
            bool shippedWithItsSurvey = false;
            if (shipment.Succeeded)
            {
                JourneyStateText = $"Waiting for OrderShipped to reach {Follower.Databases.StoreDatabase}...";
                StatementOutcome? survey = await Follower.WaitForTheSurveyAsync(orderNumber, JourneyStop.Token);
                if (survey is not null)
                {
                    await statementRan(survey);
                    shippedWithItsSurvey = survey.Succeeded;
                    JourneySteps.Add(new OrderJourneyStep($"4. {Follower.Databases.StoreDatabase} marks it as shipped and opens its survey", DateTimeOffset.Now,
                        "The link MarkShipped ran with the rows of OrderShipped. In Remanso the job SendSurveys did this once a day.", new ReadAndItsRows(survey)));
                }
                JourneyStateText = shippedWithItsSurvey ? $"The order {orderNumber} went to the warehouse and came back, with events only."
                    : JourneyStop.IsCancellationRequested ? "Stopped waiting."
                    : $"OrderShipped did not do its work in {OrderJourneyFollower.EventPatience.TotalSeconds:0} seconds: the log below says why.";
            }
            else
            {
                JourneyStateText = "The warehouse could not ship it: " + shipment.Message;
            }
            LastJourney = new OrderJourneyOutcome(orderNumber, true, shipment.Succeeded, shippedWithItsSurvey);
            await EndTheStepAsync();
        }
    }

    [RelayCommand]
    private void StopWaiting()
    {
        JourneyStop?.Cancel();
    }

    private async Task EndTheStepAsync()
    {
        JourneyStop?.Dispose();
        JourneyStop = null;
        IsFollowing = false;
        await ReadAgainAsync();
    }

    private static List<string> DatabaseNamesOf(ActivityDatabases databases)
    {
        List<string> databaseNames = [databases.StoreDatabase];
        if (databases.WarehouseDatabase is string warehouseDatabase && warehouseDatabase != databases.StoreDatabase)
        {
            databaseNames.Add(warehouseDatabase);
        }
        return databaseNames;
    }

    private static void ReplaceAll<TItem>(ObservableCollection<TItem> collection, IEnumerable<TItem> items)
    {
        collection.Clear();
        foreach (TItem item in items)
        {
            collection.Add(item);
        }
    }

    public async ValueTask DisposeAsync()
    {
        JourneyStop?.Cancel();
        await StopListeningToTheAlertsAsync();
    }
}
