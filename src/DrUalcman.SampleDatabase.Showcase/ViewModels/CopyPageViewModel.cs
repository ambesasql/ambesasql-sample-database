using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Dialogs;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.ViewModels;

public sealed partial class CopyPageViewModel(OpenedEngine engine, ProgramDialogs dialogs, Func<StatementOutcome, Task> statementRan,
    Func<Task> copyChanged, Func<SampleCopyEdition?>? editionOfTheRestoredCopy = null)
    : ObservableObject
{
    public const string RESTORE_DROPS_THE_COPY_TEXT = "Restoring this copy drops the one restored now, and what was written in it.";
    public const string SERVER_RESTORE_EXPLANATION =
        "Only dominus restores a copy on AmbesaSQL® Server: any other user gets 42501 from the server. This program shows the copy already " +
        "restored there. To restore it, connect as dominus, or follow the import guide of the sample database (site/import.html in this " +
        "repository), which also says how to install the server and give it users.";
    public const string SERVER_FILES_EXPLANATION =
        "RESTORE runs on the server, and the server reads the .zip files from its own machine: write the folder where they are as the server " +
        "sees it. It starts as the folder of the files you chose, which is right when the server runs on this machine and its account can read " +
        "them; for a server on another machine, copy the files there first. The databases go to the folder Databases of the server.";
    public const string RESTORE_CANCELLED_TEXT = "Restore cancelled: the database being restored was left out and the next one was not started.";
    private static readonly TimeSpan ElapsedRefreshInterval = TimeSpan.FromSeconds(1);

    private readonly CopySelection Selection = new CopySelection();
    private CancellationTokenSource? RestoreCancellation;
    private string? EditionRestoredWhileTheProgramIsOpen;

    [ObservableProperty]
    private string databaseFolder = DefaultDatabaseFolder.Path;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRestore), nameof(CanChangeTheCopy))]
    private bool isRestoring;

    [ObservableProperty]
    private string restoringNow = string.Empty;

    [ObservableProperty]
    private string elapsedText = string.Empty;

    [ObservableProperty]
    private string serverFolderOfTheFiles = string.Empty;

    public const string MEMORY_RESTORE_EXPLANATION =
        "The engine keeps the databases in memory, as chosen when the program started: RESTORE has no LOCATION, nothing of the copy is written " +
        "to your drive, and the copy is gone when the program closes.";

    public bool RestoresCopies => engine.RestoresCopies;

    public bool RestoresInMemory => !engine.IsOnAServer && engine.KeepsDatabasesInMemory;

    public bool RestoresOnDisk => !engine.IsOnAServer && !engine.KeepsDatabasesInMemory;

    public bool RestoresOnTheServer => engine.RestoresOnTheServer;

    public string MemoryRestoreExplanation => MEMORY_RESTORE_EXPLANATION;

    private string? FolderOfTheRestore => RestoresOnDisk ? DatabaseFolder : null;

    public string ServerRestoreExplanation => SERVER_RESTORE_EXPLANATION;

    public string ServerFilesExplanation => SERVER_FILES_EXPLANATION;

    public bool CanDropTheCopy => HasRestoredCopy && RestoresCopies;

    public ObservableCollection<SampleCopyFile> SelectedFiles { get; } = [];

    public ObservableCollection<string> SelectionProblems { get; } = [];

    public ObservableCollection<ShownStatement> PlannedStatements { get; } = [];

    public ObservableCollection<RestoredDatabase> RestoredDatabases { get; } = [];

    public ObservableCollection<string> UnregisteredDatabaseNames { get; } = [];

    public bool HasRestoredCopy => RestoredDatabases.Count > 0;

    public bool HasUnregisteredDatabases => UnregisteredDatabaseNames.Count > 0;

    public bool CanRestore => RestoresCopies && !IsRestoring && Selection.CanBeRestored;

    public bool CanChangeTheCopy => !IsRestoring;

    public bool CompletesTheRestoredCopy
    {
        get
        {
            string? editionRestored = editionOfTheRestoredCopy?.Invoke()?.ToString() ?? EditionRestoredWhileTheProgramIsOpen;
            bool completesTheRestoredCopy = HasRestoredCopy && Selection.EditionName is not null &&
                string.Equals(Selection.EditionName, editionRestored, StringComparison.OrdinalIgnoreCase) &&
                !Selection.Files.Any(copyFile => RestoredDatabases.Any(database => string.Equals(database.Name, copyFile.DatabaseName,
                    StringComparison.OrdinalIgnoreCase)));
            return completesTheRestoredCopy;
        }
    }

    public string WhatTheRestoreDoes
    {
        get
        {
            string databaseNames = string.Join(" and ", Selection.Files.Select(copyFile => copyFile.DatabaseName));
            string restoredNames = string.Join(" and ", RestoredDatabases.Select(database => database.Name));
            string whatTheRestoreDoes = !HasRestoredCopy
                ? $"Restores {databaseNames}."
                : CompletesTheRestoredCopy
                    ? $"Adds {databaseNames} to the copy restored now, next to {restoredNames}: nothing restored is dropped."
                    : $"Drops {restoredNames} first, after asking, because the copy restored now is another one or already has {databaseNames}.";
            return whatTheRestoreDoes;
        }
    }

    public async Task LoadAsync()
    {
        IReadOnlyList<RestoredDatabase> restoredDatabases = await RestoredDatabasesReader.ReadAsync(engine.Databases);
        Replace(RestoredDatabases, restoredDatabases);
        Replace(UnregisteredDatabaseNames, RestoresOnDisk ? UnregisteredDatabaseFinder.Find(DatabaseFolder, restoredDatabases) : []);
        if (restoredDatabases.Count == 0)
        {
            EditionRestoredWhileTheProgramIsOpen = null;
        }
        OnPropertyChanged(nameof(HasRestoredCopy));
        OnPropertyChanged(nameof(CanDropTheCopy));
        OnPropertyChanged(nameof(HasUnregisteredDatabases));
        RefreshWhatTheRestoreDoes();
    }

    public void ChooseCopyFilesFrom(IEnumerable<string> filePaths)
    {
        Selection.Clear();
        Selection.Add(filePaths);
        Replace(SelectedFiles, Selection.Files);
        Replace(SelectionProblems, Selection.Problems);
        if (RestoresOnTheServer && Selection.Files.Count > 0)
        {
            ServerFolderOfTheFiles = ServerSidePath.FolderOf(Selection.Files[0].FilePath);
        }
        RefreshPlannedStatements();
        OnPropertyChanged(nameof(CanRestore));
        RefreshWhatTheRestoreDoes();
    }

    private void RefreshWhatTheRestoreDoes()
    {
        OnPropertyChanged(nameof(CompletesTheRestoredCopy));
        OnPropertyChanged(nameof(WhatTheRestoreDoes));
    }

    [RelayCommand]
    private async Task ChooseCopyFilesAsync()
    {
        IReadOnlyList<string> filePaths = await dialogs.FileChooser.ChooseCopyFilesAsync();
        if (filePaths.Count > 0)
        {
            ChooseCopyFilesFrom(filePaths);
        }
    }

    [RelayCommand]
    private async Task ChooseDatabaseFolderAsync()
    {
        string? folder = await dialogs.FileChooser.ChooseFolderAsync(DatabaseFolder);
        if (folder is not null)
        {
            DatabaseFolder = folder;
            RefreshPlannedStatements();
            await LoadAsync();
        }
    }

    [RelayCommand]
    private async Task RestoreAsync()
    {
        bool previousCopyGone = true;
        if (HasRestoredCopy && !CompletesTheRestoredCopy)
        {
            previousCopyGone = await RemoveRestoredCopyAfterConfirmationAsync(RESTORE_DROPS_THE_COPY_TEXT);
        }
        if (previousCopyGone && CanRestore)
        {
            await RestoreSelectedCopyAsync();
        }
    }

    public async Task RestoreSelectedCopyAsync()
    {
        IsRestoring = true;
        RestoreCancellation = new CancellationTokenSource();
        Stopwatch restoreTime = Stopwatch.StartNew();
        Task showingElapsedTime = ShowElapsedTimeWhileRestoringAsync(restoreTime);
        Progress<SampleCopyFile> databaseStarted = new Progress<SampleCopyFile>(copyFile =>
            RestoringNow = $"Restoring {copyFile.DatabaseName} from {copyFile.FileName}...");
        IReadOnlyList<StatementOutcome> outcomes = await CopyRestorer.RestoreAsync(engine.Databases, Selection.Files, FolderOfTheRestore,
            databaseStarted, RestoreCancellation.Token, FilePathAsTheEngineReadsIt);
        IsRestoring = false;
        await showingElapsedTime;
        bool cancelled = RestoreCancellation.IsCancellationRequested;
        RestoreCancellation.Dispose();
        RestoreCancellation = null;
        RestoringNow = cancelled ? RESTORE_CANCELLED_TEXT : $"Restore finished in {TextOf(restoreTime.Elapsed)}.";
        if (outcomes.Any(outcome => outcome.Succeeded))
        {
            EditionRestoredWhileTheProgramIsOpen = Selection.EditionName;
        }
        foreach (StatementOutcome outcome in outcomes)
        {
            await statementRan(outcome);
        }
        await LoadAsync();
        await copyChanged();
    }

    [RelayCommand]
    private void CancelRestore()
    {
        RestoreCancellation?.Cancel();
    }

    [RelayCommand]
    private async Task RemoveRestoredCopyAsync()
    {
        await RemoveRestoredCopyAfterConfirmationAsync("The databases of the copy are dropped, with everything written in them.");
    }

    [RelayCommand]
    private async Task AdoptUnregisteredDatabasesAsync()
    {
        foreach (string databaseName in UnregisteredDatabaseNames.ToList())
        {
            await statementRan(await StatementRunner.RunShownAsync(engine.Databases, CopyStatements.Adopt(databaseName, DatabaseFolder)));
        }
        await LoadAsync();
        await copyChanged();
    }

    private async Task<bool> RemoveRestoredCopyAfterConfirmationAsync(string whatHappens)
    {
        string databaseNames = string.Join(" and ", RestoredDatabases.Select(database => database.Name));
        bool confirmed = await dialogs.ConfirmationAsker.ConfirmAsync($"Drop {databaseNames}?", whatHappens, "Drop");
        bool removed = false;
        if (confirmed)
        {
            IReadOnlyList<StatementOutcome> outcomes = await CopyRemover.RemoveAsync(engine.Databases, RestoredDatabases.ToList());
            foreach (StatementOutcome outcome in outcomes)
            {
                await statementRan(outcome);
            }
            removed = outcomes.All(outcome => outcome.Succeeded);
            await LoadAsync();
            await copyChanged();
        }
        return removed;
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

    private void RefreshPlannedStatements()
    {
        Replace(PlannedStatements, Selection.Files.Select(copyFile => CopyStatements.Restore(copyFile, FolderOfTheRestore,
            FilePathAsTheEngineReadsIt(copyFile))));
    }

    public string FilePathAsTheEngineReadsIt(SampleCopyFile copyFile)
    {
        string filePath = RestoresOnTheServer && ServerFolderOfTheFiles.Trim().Length > 0
            ? ServerSidePath.Combine(ServerFolderOfTheFiles, copyFile.FileName)
            : copyFile.FilePath;
        return filePath;
    }

    partial void OnServerFolderOfTheFilesChanged(string value)
    {
        RefreshPlannedStatements();
    }

    private static string TextOf(TimeSpan elapsed)
    {
        string text = elapsed.TotalHours >= 1 ? elapsed.ToString(@"h\:mm\:ss") : elapsed.ToString(@"m\:ss");
        return text;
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
