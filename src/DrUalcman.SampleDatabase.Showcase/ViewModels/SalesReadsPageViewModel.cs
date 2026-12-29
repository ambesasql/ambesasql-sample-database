using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.ViewModels;

public sealed partial class SalesReadsPageViewModel(OpenedEngine engine, Func<ActivityDatabases?> databasesOfTheCopy, Func<StatementOutcome, Task> statementRan)
    : ObservableObject, IPageThatKnowsWhenItIsShown
{
    public const string PAGE_TITLE = "A few reads";
    public const string FIRST_READ_EXPLANATION =
        "The first read that goes through the orders takes minutes in each new process on the full copy (pending 11eq of the engine); the next ones, " +
        "far less. Each read shows how long it has been running and can be cancelled: the engine stops it and writes nothing.";

    private ActivityDatabases? PreparedFor;

    [ObservableProperty]
    private string queriesOfTheEditionText = string.Empty;

    public string FirstReadExplanation => FIRST_READ_EXPLANATION;

    public ObservableCollection<ReadOnRequestViewModel> Reads { get; } = [];

    public Task PageShownAsync()
    {
        ActivityDatabases? databases = databasesOfTheCopy();
        if (databases is not null && databases != PreparedFor)
        {
            PreparedFor = databases;
            Reads.Clear();
            Reads.Add(new ReadOnRequestViewModel(engine.Databases, SalesReads.MonthlySales(databases), statementRan));
            Reads.Add(new ReadOnRequestViewModel(engine.Databases, SalesReads.TopSellingProducts(databases, DateOnly.FromDateTime(DateTime.Today)), statementRan));
            Reads.Add(new ReadOnRequestViewModel(engine.Databases, SalesReads.ProductRatings(databases), statementRan));
            QueriesOfTheEditionText = SalesReads.QueriesOfTheEdition(databases);
        }
        return Task.CompletedTask;
    }

    public Task PageLeftAsync()
    {
        return Task.CompletedTask;
    }
}
