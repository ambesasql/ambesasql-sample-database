using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.Licensing;
using DrUalcman.SampleDatabase.Showcase.Recognition;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.ViewModels;

public sealed partial class ThisCopyPageViewModel(OpenedEngine engine, StorePasswordViewModel? storePassword = null) : ObservableObject
{
    public const string EVERYTHING_RUNS_TEXT = "Everything in this copy runs with this license.";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSampleCopy))]
    private RecognizedCopy recognizedCopy = new RecognizedCopy(CopyRecognitionState.NoCopyRestored, null, string.Empty);

    [ObservableProperty]
    private string editionsText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMissingWarehouse))]
    private string? missingWarehouseText;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAutomation))]
    private string? automationText;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasBackupJobs))]
    private string? backupsText;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DropBackupJobsSql))]
    private ShownStatement? dropBackupJobsStatement;

    public CopyCatalog? Catalog { get; private set; }

    public StorePasswordViewModel? StorePassword => storePassword;

    public RunningLicense? License { get; private set; }

    public bool IsSampleCopy => RecognizedCopy.IsSampleCopy;

    public bool HasMissingWarehouse => !string.IsNullOrEmpty(MissingWarehouseText);

    public bool HasAutomation => !string.IsNullOrEmpty(AutomationText);

    public bool HasBackupJobs => !string.IsNullOrEmpty(BackupsText);

    public string DropBackupJobsSql => DropBackupJobsStatement?.Sql ?? string.Empty;

    public bool HasDatabases => Databases.Count > 0;

    public ObservableCollection<CopyDatabaseSummary> Databases { get; } = [];

    public ObservableCollection<LockedPart> LockedParts { get; } = [];

    public ObservableCollection<LockedPartsGroup> LockedPartsGroups { get; } = [];

    public ObservableCollection<WorkRowOfTheCopy> WorkRows { get; } = [];

    public ObservableCollection<ShownStatement> CatalogQueriesThatRan { get; } = [];

    public async Task LoadAsync()
    {
        RunningLicense license = await RunningLicenseReader.ReadAsync(engine.Databases);
        CopyCatalog catalog = await CopyCatalogReader.ReadAsync(engine.Databases, storePassword?.Password);
        RecognizedCopy copy = SampleCopyRecognizer.Recognize(catalog);
        IReadOnlyList<LockedPart> lockedParts = LockedPartsFinder.Find(copy, catalog, license);
        License = license;
        Catalog = catalog;
        RecognizedCopy = copy;
        EditionsText = EditionsTextOf(copy, license, lockedParts);
        MissingWarehouseText = MissingWarehouse.RestoreAgainExplanation(copy, catalog, license);
        AutomationText = copy.IsSampleCopy && CopyAutomation.HasAutomation(catalog) ? CopyAutomation.WhenItRuns(engine.Mode) : null;
        BackupsText = copy.IsSampleCopy ? CopyAutomation.BackupsExplanation(catalog) : null;
        DropBackupJobsStatement = copy.IsSampleCopy ? CopyAutomation.DropBackupJobs(catalog) : null;
        Replace(Databases, catalog.Databases.Select(CopyDatabaseSummaries.Of));
        OnPropertyChanged(nameof(HasDatabases));
        Replace(LockedParts, lockedParts);
        Replace(LockedPartsGroups, LockedPartsGroup.GroupByEdition(lockedParts));
        Replace(WorkRows, copy.IsSampleCopy
            ? [WorkRowOfTheCopy.Header(copy.Edition), .. WorkBetweenDatabases.Rows.Select(row => WorkRowOfTheCopy.Of(row, copy.Edition))]
            : []);
        Replace(CatalogQueriesThatRan,
            [new ShownStatement("The license the engine runs", RunningLicenseReader.LICENSE_QUERY + ";"), .. catalog.QueriesThatRan]);
        storePassword?.Refresh();
    }

    private static string EditionsTextOf(RecognizedCopy copy, RunningLicense license, IReadOnlyList<LockedPart> lockedParts)
    {
        string licenseText = $"The engine runs AmbesaSQL® {license.EditionName}.";
        string editionsText = licenseText;
        if (copy.IsSampleCopy)
        {
            string whatRuns = lockedParts.Count == 0
                ? EVERYTHING_RUNS_TEXT
                : "What it does not run is below, as the engine gives it, with the edition that unlocks it and its trial.";
            editionsText = $"This copy is of AmbesaSQL® {copy.Edition}. {licenseText} {whatRuns}";
        }
        return editionsText;
    }

    private static void Replace<T>(ObservableCollection<T> collection, IEnumerable<T> items)
    {
        collection.Clear();
        foreach (T item in items)
        {
            collection.Add(item);
        }
    }
}
