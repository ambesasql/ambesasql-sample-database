using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Dialogs;
using DrUalcman.SampleDatabase.Showcase.Encryption;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.Licensing;
using DrUalcman.SampleDatabase.Showcase.Statements;
using DrUalcman.SampleDatabase.Showcase.TwoServers;

namespace DrUalcman.SampleDatabase.Showcase.ViewModels;

public sealed partial class MainWindowViewModel : ObservableObject, IAsyncDisposable
{
    public const string WINDOW_TITLE = "DrUalcman Judo Enterprises sample database · AmbesaSQL®";
    public const string THIS_COPY_PAGE_TITLE = "This copy";
    public const string RESTORE_PAGE_TITLE = "Restore a copy";
    public const int MAX_STATEMENTS_SHOWN = 200;

    private readonly ProgramDialogs Dialogs;
    private readonly List<ShowcasePageEntry> AllPages = [];
    private readonly HeadquartersServer ServerOfHeadquarters = new HeadquartersServer();
    private OpenedEngine? Engine;

    [ObservableProperty]
    private ObservableObject currentPage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasEngine))]
    private LicenseBarViewModel? licenseBar;

    [ObservableProperty]
    private ShowcasePageEntry? selectedPage;

    public MainWindowViewModel(ProgramDialogs dialogs, Func<EmbeddedEngineStorage, OpenedEngine> startEmbeddedEngine)
    {
        Dialogs = dialogs;
        currentPage = new StartViewModel(startEmbeddedEngine, OpenEngineAsync);
    }

    public string WindowTitle => WINDOW_TITLE;

    public bool HasEngine => LicenseBar is not null;

    public ObservableCollection<StatementOutcome> StatementsThatRan { get; } = [];

    public ObservableCollection<ShowcasePageEntry> Pages { get; } = [];

    public ThisCopyPageViewModel? ThisCopyPage { get; private set; }

    public CopyPageViewModel? RestorePage { get; private set; }

    public LiveActivityPageViewModel? LiveActivityPage { get; private set; }

    public SalesReadsPageViewModel? SalesReadsPage { get; private set; }

    public JobsPageViewModel? JobsPage { get; private set; }

    public EventsPageViewModel? EventsPage { get; private set; }

    public RowExpiryPageViewModel? RowExpiryPage { get; private set; }

    public EncryptedTablesPageViewModel? EncryptedTablesPage { get; private set; }

    public HeadquartersPageViewModel? HeadquartersPage { get; private set; }

    public StorePasswordViewModel? StorePassword { get; private set; }

    public Task PageChange { get; private set; } = Task.CompletedTask;

    public async Task OpenEngineAsync(OpenedEngine engine)
    {
        Engine = engine;
        StatementOutcome? licenseSavedOnDisk = await MemoryEngineLicense.InstallTheLicenseSavedOnDiskAsync(engine);
        if (licenseSavedOnDisk is not null)
        {
            await RecordStatementAsync(licenseSavedOnDisk);
        }
        LicenseBarViewModel licenseBarOfTheEngine = new LicenseBarViewModel(engine, Dialogs.FileChooser, RecordStatementAsync, CopyOrLicenseChangedAsync);
        await licenseBarOfTheEngine.RefreshAsync();
        CopyPageViewModel restorePage = new CopyPageViewModel(engine, Dialogs, RecordStatementAsync, CopyOrLicenseChangedAsync,
            () => ThisCopyPage?.RecognizedCopy.Edition);
        await restorePage.LoadAsync();
        StorePasswordViewModel storePassword = new StorePasswordViewModel(engine, new StorePassword(), () => ThisCopyPage?.Catalog, RecordStatementAsync,
            StorePasswordChangedAsync);
        ThisCopyPageViewModel thisCopyPage = new ThisCopyPageViewModel(engine, storePassword);
        LiveActivityPageViewModel liveActivityPage = new LiveActivityPageViewModel(engine, ActivityDatabasesOfTheCopy, RecordStatementAsync,
            ShowRestorePageAsync, Random.Shared, storePassword);
        SalesReadsPageViewModel salesReadsPage = new SalesReadsPageViewModel(engine, ActivityDatabasesOfTheCopy, RecordStatementAsync);
        JobsPageViewModel jobsPage = new JobsPageViewModel(engine, ActivityDatabasesOfTheCopy, RecordStatementAsync, Random.Shared);
        EventsPageViewModel eventsPage = new EventsPageViewModel(engine, ActivityDatabasesOfTheCopy, RecordStatementAsync, Random.Shared,
            ServerOfHeadquarters, storePassword);
        HeadquartersPageViewModel headquartersPage = new HeadquartersPageViewModel(engine, ServerOfHeadquarters, Dialogs, RecordStatementAsync, Random.Shared);
        RowExpiryPageViewModel rowExpiryPage = new RowExpiryPageViewModel(engine, ActivityDatabasesOfTheCopy, RecordStatementAsync);
        EncryptedTablesPageViewModel encryptedTablesPage = new EncryptedTablesPageViewModel(engine, ActivityDatabasesOfTheCopy, () => ThisCopyPage?.Catalog,
            storePassword, RecordStatementAsync);
        StorePassword = storePassword;
        ThisCopyPage = thisCopyPage;
        RestorePage = restorePage;
        LiveActivityPage = liveActivityPage;
        SalesReadsPage = salesReadsPage;
        JobsPage = jobsPage;
        EventsPage = eventsPage;
        RowExpiryPage = rowExpiryPage;
        EncryptedTablesPage = encryptedTablesPage;
        HeadquartersPage = headquartersPage;
        AllPages.Clear();
        AllPages.Add(new ShowcasePageEntry(THIS_COPY_PAGE_TITLE, thisCopyPage, null));
        AllPages.Add(new ShowcasePageEntry(LiveActivityPageViewModel.PAGE_TITLE, liveActivityPage, SampleCopyEdition.Community));
        AllPages.Add(new ShowcasePageEntry(SalesReadsPageViewModel.PAGE_TITLE, salesReadsPage, SampleCopyEdition.Community));
        AllPages.Add(new ShowcasePageEntry(JobsPageViewModel.PAGE_TITLE, jobsPage, SampleCopyEdition.Remanso));
        AllPages.Add(new ShowcasePageEntry(EventsPageViewModel.PAGE_TITLE, eventsPage, SampleCopyEdition.Marea));
        AllPages.Add(new ShowcasePageEntry(RowExpiryPageViewModel.PAGE_TITLE, rowExpiryPage, SampleCopyEdition.Marea));
        AllPages.Add(new ShowcasePageEntry(EncryptedTablesPageViewModel.PAGE_TITLE, encryptedTablesPage, SampleCopyEdition.Pleamar));
        AllPages.Add(new ShowcasePageEntry(HeadquartersPageViewModel.PAGE_TITLE, headquartersPage, SampleCopyEdition.Pleamar, true));
        AllPages.Add(new ShowcasePageEntry(RESTORE_PAGE_TITLE, restorePage, null));
        LicenseBar = licenseBarOfTheEngine;
        await thisCopyPage.LoadAsync();
        RefreshPages();
        ObservableObject pageToShow = thisCopyPage.IsSampleCopy ? thisCopyPage : restorePage;
        SelectedPage = Pages.First(page => page.Page == pageToShow);
    }

    public Task RecordStatementAsync(StatementOutcome outcome)
    {
        StatementsThatRan.Insert(0, outcome);
        while (StatementsThatRan.Count > MAX_STATEMENTS_SHOWN)
        {
            StatementsThatRan.RemoveAt(StatementsThatRan.Count - 1);
        }
        return Task.CompletedTask;
    }

    public async Task CopyOrLicenseChangedAsync()
    {
        if (ThisCopyPage is not null && LicenseBar is not null)
        {
            StorePassword?.ForgetWithoutTelling();
            await LicenseBar.RefreshAsync();
            await ThisCopyPage.LoadAsync();
            ShowcasePageEntry? pageShownBefore = SelectedPage;
            RefreshPages();
            bool showTheCopy = ThisCopyPage.IsSampleCopy && (pageShownBefore is null || pageShownBefore.Page == RestorePage);
            ShowcasePageEntry? pageToShow = showTheCopy ? Pages.First(page => page.Page == ThisCopyPage) : Pages.FirstOrDefault(page => page == pageShownBefore);
            SelectedPage = pageToShow ?? Pages.First(page => page.Page == RestorePage);
        }
    }

    public ActivityDatabases? ActivityDatabasesOfTheCopy()
    {
        ActivityDatabases? databases = ThisCopyPage is null ? null : ActivityDatabases.Of(ThisCopyPage.RecognizedCopy, ThisCopyPage.Catalog);
        return databases;
    }

    private async Task StorePasswordChangedAsync()
    {
        if (ThisCopyPage is not null)
        {
            await ThisCopyPage.LoadAsync();
        }
        IPageThatKnowsWhenItIsShown? pageShown = CurrentPage as IPageThatKnowsWhenItIsShown;
        PageChange = ChangePageAsync(PageChange, pageShown, null);
        PageChange = ChangePageAsync(PageChange, null, pageShown);
        await PageChange;
    }

    private Task ShowRestorePageAsync()
    {
        ShowcasePageEntry? restoreEntry = Pages.FirstOrDefault(page => page.Page == RestorePage);
        if (restoreEntry is not null)
        {
            SelectedPage = restoreEntry;
        }
        return PageChange;
    }

    partial void OnSelectedPageChanged(ShowcasePageEntry? oldValue, ShowcasePageEntry? newValue)
    {
        if (newValue is not null)
        {
            CurrentPage = newValue.Page;
        }
        PageChange = ChangePageAsync(PageChange, oldValue?.Page as IPageThatKnowsWhenItIsShown, newValue?.Page as IPageThatKnowsWhenItIsShown);
    }

    private static async Task ChangePageAsync(Task previousChange, IPageThatKnowsWhenItIsShown? pageLeft, IPageThatKnowsWhenItIsShown? pageShown)
    {
        await previousChange;
        if (pageLeft is not null && pageLeft != pageShown)
        {
            await pageLeft.PageLeftAsync();
        }
        if (pageShown is not null && pageShown != pageLeft)
        {
            await pageShown.PageShownAsync();
        }
    }

    private void RefreshPages()
    {
        Pages.Clear();
        foreach (ShowcasePageEntry page in AllPages.Where(page => page.IsShownFor(ThisCopyPage?.RecognizedCopy.Edition, Engine?.IsOnAServer == true)))
        {
            Pages.Add(page);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await PageChange;
        if (LiveActivityPage is not null)
        {
            await LiveActivityPage.DisposeAsync();
        }
        if (JobsPage is not null)
        {
            await JobsPage.DisposeAsync();
        }
        if (EventsPage is not null)
        {
            await EventsPage.DisposeAsync();
        }
        if (HeadquartersPage is not null)
        {
            await HeadquartersPage.DisposeAsync();
        }
        await ServerOfHeadquarters.DisposeAsync();
        if (Engine is not null)
        {
            await Engine.DisposeAsync();
            Engine = null;
        }
    }
}
