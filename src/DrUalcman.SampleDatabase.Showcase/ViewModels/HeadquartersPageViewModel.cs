using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Dialogs;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.Events;
using DrUalcman.SampleDatabase.Showcase.Licensing;
using DrUalcman.SampleDatabase.Showcase.Statements;
using DrUalcman.SampleDatabase.Showcase.TwoServers;

namespace DrUalcman.SampleDatabase.Showcase.ViewModels;

public sealed partial class HeadquartersPageViewModel : ObservableObject, IPageThatKnowsWhenItIsShown, IAsyncDisposable
{
    public const string PAGE_TITLE = "Headquarters";
    public const string DATABASE_PLACEHOLDER = "dominus enters without one; any other user gives Headquarters";
    public const string WHAT_IT_IS_TEXT =
        "In Pleamar, Headquarters lives alone on a second AmbesaSQL® Server and only receives what Store sends: the sales of each day " +
        "(DailySalesClosed, from the job CloseDailySales every night) and how many athletes each category of a tournament has after each entry " +
        "(EntryConfirmed, from a trigger of TournamentEntries). Its two links subscribe from that server to the server of Store, by TLS, with the key " +
        "of the GRANT of Store. Events between servers are of AmbesaSQL® Pleamar, on both servers.";
    public const string SETUP_IS_NOT_OF_THIS_PROGRAM_TEXT =
        "Installing the second server and giving it users is not done by this program: the import guide of the sample database says how " +
        "(site/import.html in this repository).";
    public const string BETWEEN_THE_SERVERS_TEXT =
        "The copy brings the links from 'store-server:7151', which does not exist: they stay 'NO SERVER'. There is no ALTER EVENT LINK, so they are " +
        "created again with the address of the server of Store as the server of Headquarters reaches it, and with CERTIFICATE when that server has " +
        "its own certificate. The GRANT of Store names the server of Headquarters by its ServerName, the setting of ambesasql-server.json, which " +
        "SQL does not show: write it as it is there. Dropping the links of the copy warns that store-server:7151 was not told: it is expected.";
    private static readonly TimeSpan ElapsedRefreshInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan LinkPatience = TimeSpan.FromSeconds(45);

    private readonly OpenedEngine EngineOfStore;
    private readonly HeadquartersServer Headquarters;
    private readonly ProgramDialogs Dialogs;
    private readonly Func<StatementOutcome, Task> StatementRan;
    private readonly Random RandomChoice;
    private CancellationTokenSource? RestoreCancellation;
    private CancellationTokenSource? JourneyStop;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRestoreHeadquarters), nameof(CannotRestoreHeadquarters), nameof(CanWorkBetweenTheServers),
        nameof(CanFollowAnEntry))]
    private bool isConnected;

    [ObservableProperty]
    private string connectedText = string.Empty;

    [ObservableProperty]
    private string licenseOfTheServerText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRestoreHeadquarters), nameof(CannotRestoreHeadquarters), nameof(CanWorkBetweenTheServers),
        nameof(CanFollowAnEntry))]
    private bool hasHeadquarters;

    [ObservableProperty]
    private string headquartersText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRestoreHeadquarters))]
    private string? headquartersFile;

    [ObservableProperty]
    private string serverFolderOfTheFile = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRestoreHeadquarters), nameof(CanFollowAnEntry))]
    private bool isRestoring;

    [ObservableProperty]
    private string restoreText = string.Empty;

    [ObservableProperty]
    private string elapsedText = string.Empty;

    [ObservableProperty]
    private string serverNameOfHeadquarters = TwoServersStatements.SERVER_NAME_OF_HEADQUARTERS_IN_THE_COPY;

    [ObservableProperty]
    private string storeServerAddress;

    [ObservableProperty]
    private string storeServerFingerprint;

    [ObservableProperty]
    private string linksText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanFollowAnEntry), nameof(CanWorkBetweenTheServers))]
    private bool isWorking;

    [ObservableProperty]
    private string journeyStateText = string.Empty;

    public HeadquartersPageViewModel(OpenedEngine engineOfStore, HeadquartersServer headquarters, ProgramDialogs dialogs,
        Func<StatementOutcome, Task> statementRan, Random random)
    {
        EngineOfStore = engineOfStore;
        Headquarters = headquarters;
        Dialogs = dialogs;
        StatementRan = statementRan;
        RandomChoice = random;
        storeServerAddress = engineOfStore.Server?.Address ?? string.Empty;
        storeServerFingerprint = engineOfStore.Server?.CertificateFingerprint ?? string.Empty;
        Server = new ServerConnectionFormViewModel(ConnectedAsync, ServerConnectionSettings.DEFAULT_PORT.ToString(System.Globalization.CultureInfo.InvariantCulture),
            DATABASE_PLACEHOLDER);
        RefreshStatements();
    }

    public ServerConnectionFormViewModel Server { get; }

    public string WhatItIsText => WHAT_IT_IS_TEXT;

    public string SetupIsNotOfThisProgramText => SETUP_IS_NOT_OF_THIS_PROGRAM_TEXT;

    public string BetweenTheServersText => BETWEEN_THE_SERVERS_TEXT;

    public string ServerFilesExplanation => CopyPageViewModel.SERVER_FILES_EXPLANATION;

    public bool IsNotConnected => !IsConnected;

    public bool IsDominusOnTheServerOfHeadquarters => Headquarters.Engine?.RestoresOnTheServer == true;

    public bool IsDominusOnTheServerOfStore => EngineOfStore.RestoresOnTheServer;

    public bool CanRestoreHeadquarters => IsConnected && !HasHeadquarters && IsDominusOnTheServerOfHeadquarters && HeadquartersFile is not null && !IsRestoring;

    public bool CannotRestoreHeadquarters => IsConnected && !HasHeadquarters && !IsDominusOnTheServerOfHeadquarters;

    public bool ChoosesTheFileOfHeadquarters => IsConnected && !HasHeadquarters && IsDominusOnTheServerOfHeadquarters;

    public bool CanWorkBetweenTheServers => IsConnected && HasHeadquarters && !IsWorking;

    public bool CanFollowAnEntry => IsConnected && HasHeadquarters && !IsWorking && !IsRestoring;

    public ObservableCollection<HeadquartersTable> Tables { get; } = [];

    public ObservableCollection<HeadquartersLink> Links { get; } = [];

    public ObservableCollection<ShownStatement> ReadStatements { get; } = [];

    public ObservableCollection<ShownStatement> LinkStatements { get; } = [];

    public ObservableCollection<OrderJourneyStep> JourneySteps { get; } = [];

    public ShownStatement? GrantStatement { get; private set; }

    public ShownStatement? PlannedRestore { get; private set; }

    public EntryJourneyOutcome? LastJourney { get; private set; }

    public async Task PageShownAsync()
    {
        if (Headquarters.Engine is not null)
        {
            await ReadAgainAsync();
        }
    }

    public Task PageLeftAsync()
    {
        JourneyStop?.Cancel();
        return Task.CompletedTask;
    }

    public async Task ConnectedAsync(OpenedEngine engineOfHeadquarters)
    {
        await Headquarters.ConnectToAsync(engineOfHeadquarters);
        IsConnected = true;
        OnPropertyChanged(nameof(IsNotConnected));
        OnPropertyChanged(nameof(IsDominusOnTheServerOfHeadquarters));
        OnPropertyChanged(nameof(ChoosesTheFileOfHeadquarters));
        ConnectedText = $"Connected to {engineOfHeadquarters.Description}.";
        await ReadAgainAsync();
    }

    [RelayCommand]
    public async Task DisconnectAsync()
    {
        JourneyStop?.Cancel();
        await Headquarters.ForgetAsync();
        IsConnected = false;
        HasHeadquarters = false;
        OnPropertyChanged(nameof(IsNotConnected));
        OnPropertyChanged(nameof(ChoosesTheFileOfHeadquarters));
        ConnectedText = string.Empty;
        LicenseOfTheServerText = string.Empty;
        Tables.Clear();
        Links.Clear();
        ReadStatements.Clear();
    }

    [RelayCommand]
    public async Task ReadAgainAsync()
    {
        if (Headquarters.Engine is OpenedEngine engineOfHeadquarters)
        {
            RunningLicense license = await RunningLicenseReader.ReadAsync(engineOfHeadquarters.Databases);
            LicenseOfTheServerText = "Its license: " + license.Summary + (license.Attention is null ? "." : ". " + license.Attention) + " " +
                LicenseBarViewModel.HOW_THE_SERVER_GETS_ITS_LICENSE;
            IReadOnlyList<RestoredDatabase> restored = await RestoredDatabasesReader.ReadAsync(engineOfHeadquarters.Databases);
            bool headquartersIsRestored = restored.Any(database => database.Name == SampleDatabaseNames.HEADQUARTERS);
            if (headquartersIsRestored)
            {
                HeadquartersRead read = await HeadquartersReader.ReadAsync(engineOfHeadquarters.Databases);
                foreach (StatementOutcome outcome in read.Outcomes)
                {
                    await StatementRan(outcome);
                }
                ReplaceAll(ReadStatements, read.Outcomes.Select(outcome => outcome.Statement));
                ReplaceAll(Tables, read.Tables);
                ReplaceAll(Links, read.Links);
                HasHeadquarters = read.IsHeadquartersOfTheCopy;
                HeadquartersText = read.IsHeadquartersOfTheCopy
                    ? "Headquarters is the third database of the copy of Pleamar: it has DailySales and TournamentEntrySummaries, and the links that fill them."
                    : read.Outcomes.All(outcome => outcome.Succeeded)
                        ? "This Headquarters is not the one of the sample database: it does not have DailySales and TournamentEntrySummaries."
                        : "The catalog of Headquarters cannot be read: " + string.Join(" ", read.Outcomes.Where(outcome => !outcome.Succeeded).Select(outcome => outcome.Message));
                LinksText = LinksTextOf(read.Links);
            }
            else
            {
                HasHeadquarters = false;
                Tables.Clear();
                Links.Clear();
                ReadStatements.Clear();
                HeadquartersText = IsDominusOnTheServerOfHeadquarters
                    ? "Headquarters is not restored on this server yet: choose DrUalcman-Pleamar-Headquarters.zip below."
                    : "Headquarters is not restored on this server, or this user cannot see it. Only dominus restores it.";
            }
            Headquarters.HasHeadquarters = HasHeadquarters;
            OnPropertyChanged(nameof(ChoosesTheFileOfHeadquarters));
        }
    }

    [RelayCommand]
    private async Task ChooseTheFileOfHeadquartersAsync()
    {
        IReadOnlyList<string> filePaths = await Dialogs.FileChooser.ChooseCopyFilesAsync();
        string? headquartersPath = filePaths.FirstOrDefault(filePath => SampleCopyFileName.Parse(filePath)?.DatabaseName == SampleDatabaseNames.HEADQUARTERS);
        ChooseTheFileOfHeadquarters(headquartersPath);
        if (headquartersPath is null && filePaths.Count > 0)
        {
            RestoreText = "Choose DrUalcman-Pleamar-Headquarters.zip: Store and Warehouse go on the server of Store, in «Restore a copy».";
        }
    }

    public void ChooseTheFileOfHeadquarters(string? headquartersPath)
    {
        HeadquartersFile = headquartersPath;
        RestoreText = string.Empty;
        if (headquartersPath is not null)
        {
            ServerFolderOfTheFile = ServerSidePath.FolderOf(headquartersPath);
        }
        RefreshPlannedRestore();
    }

    [RelayCommand]
    public async Task RestoreHeadquartersAsync()
    {
        if (CanRestoreHeadquarters && Headquarters.Engine is OpenedEngine engineOfHeadquarters && SampleCopyFileName.Parse(HeadquartersFile!) is SampleCopyFile copyFile)
        {
            IsRestoring = true;
            RestoreCancellation = new CancellationTokenSource();
            Stopwatch restoreTime = Stopwatch.StartNew();
            Task showingElapsedTime = ShowElapsedTimeWhileRestoringAsync(restoreTime);
            RestoreText = $"Restoring {copyFile.DatabaseName} on the server of Headquarters...";
            IReadOnlyList<StatementOutcome> outcomes = await CopyRestorer.RestoreAsync(engineOfHeadquarters.Databases, [copyFile], null,
                new Progress<SampleCopyFile>(), RestoreCancellation.Token, FilePathAsTheServerReadsIt);
            IsRestoring = false;
            await showingElapsedTime;
            RestoreCancellation.Dispose();
            RestoreCancellation = null;
            foreach (StatementOutcome outcome in outcomes)
            {
                await StatementRan(outcome);
            }
            RestoreText = outcomes.All(outcome => outcome.Succeeded)
                ? $"Restore finished in {ElapsedText}."
                : "The server did not restore it: " + string.Join(" ", outcomes.Select(outcome => outcome.Message));
            await ReadAgainAsync();
        }
    }

    [RelayCommand]
    private void CancelRestore()
    {
        RestoreCancellation?.Cancel();
    }

    [RelayCommand]
    public async Task GiveTheEventsToHeadquartersAsync()
    {
        if (GrantStatement is not null && await Dialogs.ConfirmationAsker.ConfirmAsync("Give the events of Store to Headquarters?",
                "The GRANT runs on the server of Store, as you are connected to it, and lets the links of Headquarters subscribe with their key.", "Run it"))
        {
            IsWorking = true;
            StatementOutcome outcome = await StatementRunner.RunShownAsync(EngineOfStore.Databases, GrantStatement);
            await StatementRan(outcome);
            LinksText = outcome.Succeeded
                ? "The server of Store gives the two events to Headquarters. Now create the links again, if they are not CONNECTED."
                : "The server of Store did not run it: " + outcome.Message;
            IsWorking = false;
        }
    }

    [RelayCommand]
    public async Task CreateTheLinksAgainAsync()
    {
        if (Headquarters.Engine is OpenedEngine engineOfHeadquarters && await Dialogs.ConfirmationAsker.ConfirmAsync(
                "Create the links of Headquarters again?",
                "Each link is dropped and created again on the server of Headquarters, from the address of the server of Store. What it received " +
                "and did not process yet is dropped with it.", "Create them"))
        {
            IsWorking = true;
            List<StatementOutcome> outcomes = [];
            foreach (ShownStatement linkStatement in LinkStatements.ToList())
            {
                StatementOutcome outcome = await StatementRunner.RunShownAsync(engineOfHeadquarters.Databases, linkStatement);
                outcomes.Add(outcome);
                await StatementRan(outcome);
            }
            if (outcomes.All(outcome => outcome.Succeeded))
            {
                LinksText = "Created again: waiting for them to subscribe to the server of Store...";
                await WaitForTheLinksAsync(engineOfHeadquarters);
            }
            else
            {
                LinksText = "The server of Headquarters did not run all of it: " + string.Join(" ", outcomes.Where(outcome => !outcome.Succeeded).Select(outcome => outcome.Message));
            }
            IsWorking = false;
            await ReadAgainAsync();
        }
    }

    public async Task<IReadOnlyList<HeadquartersLink>> WaitForTheLinksAsync(OpenedEngine engineOfHeadquarters)
    {
        DateTime giveUpAt = DateTime.UtcNow + LinkPatience;
        IReadOnlyList<HeadquartersLink> links = [];
        bool settled = false;
        StatementOutcome? lastRead = null;
        while (!settled && DateTime.UtcNow < giveUpAt)
        {
            lastRead = await HeadquartersReader.ReadLinksAsync(engineOfHeadquarters.Databases);
            links = HeadquartersReader.LinksIn(lastRead);
            settled = !lastRead.Succeeded || (links.Count > 0 && links.All(link => link.IsSettled));
            if (!settled)
            {
                await Task.Delay(ElapsedRefreshInterval);
            }
        }
        if (lastRead is not null)
        {
            await StatementRan(lastRead);
        }
        return links;
    }

    [RelayCommand]
    public async Task FollowAnEntryAsync()
    {
        if (CanFollowAnEntry && Headquarters.Engine is OpenedEngine engineOfHeadquarters)
        {
            IsWorking = true;
            JourneyStop = new CancellationTokenSource();
            JourneySteps.Clear();
            JourneyStateText = "Looking for a customer who fits a category of the last tournament...";
            EntryFollower follower = new EntryFollower(EngineOfStore.Databases, engineOfHeadquarters.Databases, RandomChoice);
            AthleteSearch search = await follower.FindAnAthleteWhoFitsAsync(StatementRan);
            if (search.Entry is TournamentEntryToMake entry)
            {
                StatementOutcome before = await follower.ReadSummaryAsync(entry);
                await StatementRan(before);
                long? entriesBefore = EntryFollower.EntriesIn(before);
                JourneySteps.Add(new OrderJourneyStep($"1. Headquarters, before: {entry.TournamentName}, category {entry.CategoryCode}", DateTimeOffset.Now,
                    "The summary as the link ReceiveEntries left it, on the server of Headquarters.", new ReadAndItsRows(before)));
                StatementOutcome entered = await follower.EnterAsync(entry);
                await StatementRan(entered);
                JourneySteps.Add(new OrderJourneyStep($"2. Store enters the athlete {entry.AthleteId}", DateTimeOffset.Now,
                    "On the server of Store. The trigger TournamentEntries_send_confirmed sends EntryConfirmed when the INSERT commits, and the server " +
                    "queues it for Headquarters.", new ReadAndItsRows(entered)));
                long? entriesAfter = null;
                if (entered.Succeeded)
                {
                    JourneyStateText = "Waiting for EntryConfirmed to reach the other server...";
                    StatementOutcome? summary = await follower.WaitForTheSummaryAsync(entry, entriesBefore, JourneyStop.Token);
                    if (summary is not null)
                    {
                        await StatementRan(summary);
                        entriesAfter = EntryFollower.EntriesIn(summary);
                        JourneySteps.Add(new OrderJourneyStep("3. Headquarters updates its summary", DateTimeOffset.Now,
                            "The link ReceiveEntries ran its MERGE with the rows of EntryConfirmed, on the server of Headquarters.", new ReadAndItsRows(summary)));
                    }
                }
                LastJourney = new EntryJourneyOutcome(entry, entered.Succeeded, entriesBefore, entriesAfter);
                JourneyStateText = LastJourney.ReachedHeadquarters ? "The entry went from one server to the other, with events only."
                    : !entered.Succeeded ? "Store did not take the entry: " + entered.Message
                    : JourneyStop.IsCancellationRequested ? "Stopped waiting."
                    : $"The summary did not change in {EntryFollower.EventPatience.TotalSeconds:0} seconds: the state of the links and the log in «Events» say why.";
            }
            else
            {
                LastJourney = new EntryJourneyOutcome(null, false, null, null);
                JourneyStateText = "It could not find an athlete: " + search.Failure;
            }
            JourneyStop.Dispose();
            JourneyStop = null;
            IsWorking = false;
            await ReadAgainAsync();
        }
    }

    [RelayCommand]
    private void StopWaiting()
    {
        JourneyStop?.Cancel();
    }

    partial void OnServerNameOfHeadquartersChanged(string value)
    {
        RefreshStatements();
    }

    partial void OnStoreServerAddressChanged(string value)
    {
        RefreshStatements();
    }

    partial void OnStoreServerFingerprintChanged(string value)
    {
        RefreshStatements();
    }

    partial void OnServerFolderOfTheFileChanged(string value)
    {
        RefreshPlannedRestore();
    }

    private void RefreshStatements()
    {
        GrantStatement = TwoServersStatements.GrantTheEventsTo(ServerNameOfHeadquarters.Trim());
        OnPropertyChanged(nameof(GrantStatement));
        ReplaceAll(LinkStatements, TwoServersStatements.LinksOfHeadquarters.Select(linkName =>
            TwoServersStatements.RecreateLink(linkName, StoreServerAddress, StoreServerFingerprint)));
    }

    private void RefreshPlannedRestore()
    {
        SampleCopyFile? copyFile = HeadquartersFile is null ? null : SampleCopyFileName.Parse(HeadquartersFile);
        PlannedRestore = copyFile is null ? null : CopyStatements.Restore(copyFile, null, FilePathAsTheServerReadsIt(copyFile));
        OnPropertyChanged(nameof(PlannedRestore));
    }

    private string FilePathAsTheServerReadsIt(SampleCopyFile copyFile)
    {
        string filePath = ServerFolderOfTheFile.Trim().Length > 0 ? ServerSidePath.Combine(ServerFolderOfTheFile, copyFile.FileName) : copyFile.FilePath;
        return filePath;
    }

    private async Task ShowElapsedTimeWhileRestoringAsync(Stopwatch restoreTime)
    {
        while (IsRestoring)
        {
            ElapsedText = TextOf(restoreTime.Elapsed);
            await Task.Delay(ElapsedRefreshInterval);
        }
        ElapsedText = TextOf(restoreTime.Elapsed);
    }

    private static string LinksTextOf(IReadOnlyList<HeadquartersLink> links)
    {
        string text = links.Count == 0 ? "Headquarters has no links."
            : links.All(link => link.IsConnected) ? "Both links are CONNECTED: what Store sends arrives as it is sent."
            : "Not every link is CONNECTED: the meaning of each state is next to it.";
        return text;
    }

    private static string TextOf(TimeSpan elapsed)
    {
        string text = elapsed.TotalHours >= 1 ? elapsed.ToString(@"h\:mm\:ss") : elapsed.ToString(@"m\:ss");
        return text;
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
        RestoreCancellation?.Cancel();
        await Headquarters.ForgetAsync();
    }
}
