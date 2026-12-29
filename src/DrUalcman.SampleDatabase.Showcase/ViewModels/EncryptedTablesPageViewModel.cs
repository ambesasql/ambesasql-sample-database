using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Encryption;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.Licensing;
using DrUalcman.SampleDatabase.Showcase.Recognition;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.ViewModels;

public sealed partial class EncryptedTablesPageViewModel(OpenedEngine engine, Func<ActivityDatabases?> databasesOfTheCopy, Func<CopyCatalog?> catalogOfTheCopy,
    StorePasswordViewModel storePassword, Func<StatementOutcome, Task> statementRan) : ObservableObject, IPageThatKnowsWhenItIsShown
{
    public const string PAGE_TITLE = "Encrypted tables";
    public const string WHAT_ENCRYPTION_DOES_TEXT =
        "In Pleamar, Store has an encryption key (CREATE DATABASE ... PASSWORD) and four tables with personal data say ENCRYPTED: their records, " +
        "their indexes and their files are encrypted on disk, and the catalog does not count their rows. A session that has not given the password " +
        "uses the rest of Store as always, and any statement that touches an encrypted table is EncryptionKeyNotOpenException (28000). Once the " +
        "session gives it, they are SQL like any other table: JOIN, indexes, ORDER BY.";
    public const string NOTHING_RUNS_ALONE_TEXT =
        "Nothing that runs by itself reads these tables: no trigger of a table that is not encrypted, no job, no row expiry, no event. Those run " +
        "in sessions of the engine that never have the password, so the copy keeps them away from the encrypted tables: a row of Payrolls never " +
        "travels in an event to Warehouse or Headquarters.";
    public const string STORE_NOT_RESTORED_TEXT = "Store is not restored: restore the copy of Pleamar to see its encrypted tables.";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLockedStore))]
    private string lockedStoreText = string.Empty;

    [ObservableProperty]
    private string tablesFailure = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TablesSql))]
    private ShownStatement? tablesStatement;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedTable), nameof(SelectedTableTitle))]
    private EncryptedTable? selectedTable;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTableRead))]
    private ReadAndItsRows? tableRead;

    public string WhatEncryptionDoesText => WHAT_ENCRYPTION_DOES_TEXT;

    public string NothingRunsAloneText => NOTHING_RUNS_ALONE_TEXT;

    public string TrialLink => EditionTrialLink.For(SampleCopyEdition.Pleamar);

    public string TrialText => $"Try AmbesaSQL® Pleamar: {TrialLink}";

    public StorePasswordViewModel StorePassword => storePassword;

    public bool HasLockedStore => LockedStoreText.Length > 0;

    public bool HasSelectedTable => SelectedTable is not null;

    public string SelectedTableTitle => SelectedTable?.Name ?? string.Empty;

    public bool HasTableRead => TableRead is not null;

    public string TablesSql => TablesStatement?.Sql ?? string.Empty;

    public ObservableCollection<EncryptedTable> Tables { get; } = [];

    public Task SelectedTableShown { get; private set; } = Task.CompletedTask;

    public async Task PageShownAsync()
    {
        storePassword.Refresh();
        await ReadAgainAsync();
    }

    public Task PageLeftAsync()
    {
        return Task.CompletedTask;
    }

    [RelayCommand]
    public async Task ReadAgainAsync()
    {
        ActivityDatabases? databases = databasesOfTheCopy();
        DatabaseCatalog? store = catalogOfTheCopy()?.Database(SampleDatabaseNames.STORE);
        string? selectedName = SelectedTable?.Name;
        Tables.Clear();
        TableRead = null;
        SelectedTable = null;
        if (databases is null || store is null)
        {
            LockedStoreText = STORE_NOT_RESTORED_TEXT;
            TablesStatement = null;
            TablesFailure = string.Empty;
        }
        else if (!store.CatalogIsReadable)
        {
            LockedStoreText = "The license running now does not use Store, nor its catalog, because it has an encryption key: only AmbesaSQL® Pleamar " +
                "(and Developer, inside its application) reads encrypted data. The engine says: " + store.UnreadableCatalogMessage;
            TablesStatement = null;
            TablesFailure = string.Empty;
        }
        else
        {
            LockedStoreText = string.Empty;
            EncryptedTablesRead read = await EncryptedTablesReader.ReadAsync(engine.Databases, databases.StoreDatabase, storePassword.Password);
            await statementRan(read.Outcome);
            TablesStatement = read.Outcome.Statement;
            TablesFailure = read.Outcome.Succeeded ? string.Empty : read.Outcome.Message;
            foreach (EncryptedTable table in read.Tables)
            {
                Tables.Add(table);
            }
            EncryptedTable? sameTable = selectedName is null ? null : read.Tables.FirstOrDefault(table => table.Name == selectedName);
            if (sameTable is not null)
            {
                SelectedTable = sameTable;
                await SelectedTableShown;
            }
        }
    }

    partial void OnSelectedTableChanged(EncryptedTable? value)
    {
        if (value is not null)
        {
            SelectedTableShown = ReadTableAsync(SelectedTableShown, value);
        }
    }

    private async Task ReadTableAsync(Task previousRead, EncryptedTable table)
    {
        await previousRead;
        ActivityDatabases? databases = databasesOfTheCopy();
        if (databases is not null)
        {
            StatementOutcome outcome = await EncryptedTablesReader.ReadTableAsync(engine.Databases, databases.StoreDatabase, table.Name, storePassword.Password);
            await statementRan(outcome);
            TableRead = new ReadAndItsRows(outcome);
        }
    }
}
