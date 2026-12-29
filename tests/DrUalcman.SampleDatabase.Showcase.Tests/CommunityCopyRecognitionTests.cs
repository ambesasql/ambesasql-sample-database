using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Recognition;
using DrUalcman.SampleDatabase.Showcase.ViewModels;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

[Collection(CommunityCopyCollection.NAME)]
public sealed class CommunityCopyRecognitionTests(CommunityCopyFiles copy)
{
    [Fact]
    public async Task The_copy_of_Community_is_recognized_by_DrUalcman_and_everything_in_it_runs()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start();
        await program.RestoreAsync(copy.Files);

        ThisCopyPageViewModel thisCopy = await program.OpenThisCopyPageAsync();

        Assert.Equal(CopyRecognitionState.SampleCopy, thisCopy.RecognizedCopy.State);
        Assert.Equal(SampleCopyEdition.Community, thisCopy.RecognizedCopy.Edition);
        Assert.Equal("The copy of AmbesaSQL® Community", thisCopy.RecognizedCopy.Headline);
        Assert.Empty(thisCopy.LockedParts);
        Assert.Contains(ThisCopyPageViewModel.EVERYTHING_RUNS_TEXT, thisCopy.EditionsText);
        CopyDatabaseSummary database = Assert.Single(thisCopy.Databases);
        Assert.Equal(SampleDatabaseNames.COMMUNITY_DATABASE, database.Name);
        Assert.StartsWith("47 tables, 0 event queues, ", database.TablesAndSize);
        Assert.Contains("Orders", database.BiggestTables);
        Assert.False(thisCopy.HasAutomation);
        Assert.False(thisCopy.HasBackupJobs);
        WorkRowOfTheCopy header = thisCopy.WorkRows[0];
        Assert.Equal("Community (this copy)", Assert.Single(header.Cells, cell => cell.IsThisEdition).Text);
        Assert.Equal(WorkBetweenDatabases.Rows.Count + 1, thisCopy.WorkRows.Count);
        Assert.All(thisCopy.CatalogQueriesThatRan, query => Assert.DoesNotContain("FROM Orders", query.Sql, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task After_restoring_a_copy_the_window_shows_This_copy_and_only_its_pages()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start();
        MainWindowViewModel mainWindow = new MainWindowViewModel(program.Dialogs, _ => program.Engine);
        await mainWindow.OpenEngineAsync(program.Engine);
        Assert.IsType<CopyPageViewModel>(mainWindow.CurrentPage);
        mainWindow.RestorePage!.DatabaseFolder = program.DatabaseFolder;
        mainWindow.RestorePage.ChooseCopyFilesFrom(copy.Files);

        await mainWindow.RestorePage.RestoreSelectedCopyAsync();

        ThisCopyPageViewModel thisCopy = Assert.IsType<ThisCopyPageViewModel>(mainWindow.CurrentPage);
        Assert.Equal(SampleCopyEdition.Community, thisCopy.RecognizedCopy.Edition);
        Assert.Equal([MainWindowViewModel.THIS_COPY_PAGE_TITLE, LiveActivityPageViewModel.PAGE_TITLE, SalesReadsPageViewModel.PAGE_TITLE,
            MainWindowViewModel.RESTORE_PAGE_TITLE], mainWindow.Pages.Select(page => page.Title));
    }
}
