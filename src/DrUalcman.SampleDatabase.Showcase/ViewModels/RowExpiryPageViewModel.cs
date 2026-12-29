using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.Licensing;
using DrUalcman.SampleDatabase.Showcase.RowExpiry;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.ViewModels;

public sealed partial class RowExpiryPageViewModel(OpenedEngine engine, Func<ActivityDatabases?> databasesOfTheCopy, Func<StatementOutcome, Task> statementRan)
    : ObservableObject, IPageThatKnowsWhenItIsShown
{
    public const string PAGE_TITLE = "Row expiry";
    public const string WHAT_EXPIRY_DOES_TEXT =
        "From Marea, a table can say how long its rows live (ALTER TABLE ... SET TTL ON column FOR INTERVAL ...): a pass of the engine, every hour " +
        "unless the database says otherwise, deletes the rows whose column is older, in batches, or moves them to another table with TTL ... TO. " +
        "Each pass is in JOB_RUNS, as a job of type TTL named as its table. With the engine inside this program, the passes only run while the " +
        "program is open.";

    private ActivityDatabases? PreparedFor;

    [ObservableProperty]
    private string tablesFailure = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotLicensedExpiries))]
    private string notLicensedText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedTable), nameof(SelectedTableTitle))]
    private TableWithExpiry? selectedTable;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PassesSql))]
    private ShownStatement? passesStatement;

    [ObservableProperty]
    private string passesText = string.Empty;

    public string WhatExpiryDoesText => WHAT_EXPIRY_DOES_TEXT;

    public bool HasNotLicensedExpiries => NotLicensedText.Length > 0;

    public bool HasSelectedTable => SelectedTable is not null;

    public string SelectedTableTitle => SelectedTable?.DatabaseAndTable ?? string.Empty;

    public string PassesSql => PassesStatement?.Sql ?? string.Empty;

    public ObservableCollection<TableWithExpiry> Tables { get; } = [];

    public ObservableCollection<ShownStatement> TableStatements { get; } = [];

    public ObservableCollection<RowExpiryPass> SelectedTablePasses { get; } = [];

    public Task SelectedTableShown { get; private set; } = Task.CompletedTask;

    public async Task PageShownAsync()
    {
        ActivityDatabases? databases = databasesOfTheCopy();
        if (databases is not null && databases != PreparedFor)
        {
            PreparedFor = databases;
            SelectedTable = null;
        }
        if (PreparedFor is not null)
        {
            await ReadAgainAsync();
        }
    }

    public Task PageLeftAsync()
    {
        return Task.CompletedTask;
    }

    [RelayCommand]
    public async Task ReadAgainAsync()
    {
        if (PreparedFor is ActivityDatabases databases)
        {
            List<string> databaseNames = [databases.StoreDatabase];
            if (databases.WarehouseDatabase is string warehouseDatabase && warehouseDatabase != databases.StoreDatabase)
            {
                databaseNames.Add(warehouseDatabase);
            }
            RowExpiryRead read = await RowExpiryReader.ReadAsync(engine.Databases, databaseNames);
            foreach (StatementOutcome outcome in read.Outcomes)
            {
                await statementRan(outcome);
            }
            TableStatements.Clear();
            foreach (StatementOutcome outcome in read.Outcomes)
            {
                TableStatements.Add(outcome.Statement);
            }
            TablesFailure = string.Join(" ", read.Outcomes.Where(outcome => !outcome.Succeeded).Select(outcome => outcome.Message));
            string? selectedName = SelectedTable?.DatabaseAndTable;
            Tables.Clear();
            foreach (TableWithExpiry table in read.Tables)
            {
                Tables.Add(table);
            }
            NotLicensedText = read.Tables.Any(table => table.IsNotLicensed)
                ? "The license running now does not run the row expiries marked NOT LICENSED: their rows stay until AmbesaSQL® Marea runs them, " +
                  "and its trial is at " + EditionTrialLink.For(SampleCopyEdition.Marea) + "."
                : string.Empty;
            TableWithExpiry? sameTable = selectedName is null ? null : read.Tables.FirstOrDefault(table => table.DatabaseAndTable == selectedName);
            if (sameTable is not null)
            {
                SelectedTable = sameTable;
            }
        }
    }

    partial void OnSelectedTableChanged(TableWithExpiry? value)
    {
        if (value is not null)
        {
            SelectedTableShown = ShowTableAsync(SelectedTableShown, value);
        }
    }

    private async Task ShowTableAsync(Task previousShow, TableWithExpiry table)
    {
        await previousShow;
        RowExpiryPassesRead read = await RowExpiryReader.ReadPassesAsync(engine.Databases, table.Database, table.Table);
        await statementRan(read.Outcome);
        PassesStatement = read.Outcome.Statement;
        SelectedTablePasses.Clear();
        foreach (RowExpiryPass pass in read.Passes)
        {
            SelectedTablePasses.Add(pass);
        }
        string whatTheRowsAre = table.Target is null ? "deleted" : $"moved to {table.Target}";
        PassesText = !read.Outcome.Succeeded ? read.Outcome.Message
            : read.Passes.Count == 0 ? $"The row expiry of {table.Table} has not passed yet in this copy: its next pass is at {table.NextPassText}."
            : $"The last {read.Passes.Count} passes of {table.Table}, newest first. Rows: those {whatTheRowsAre}; skipped: those that could not go, " +
              "which the next pass tries again.";
    }
}
