using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Recognition;
using DrUalcman.SampleDatabase.Showcase.Statements;
using DrUalcman.SampleDatabase.Showcase.ViewModels;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

public sealed class NotASampleCopyTests
{
    [Fact]
    public async Task A_database_called_DrUalcman_without_the_tables_of_the_model_is_not_a_copy_and_nothing_is_guessed()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start();
        StatementOutcome create = await StatementRunner.RunShownAsync(program.Engine.Databases, new ShownStatement("Create a database",
            $"CREATE DATABASE DrUalcman LOCATION {SqlTextLiteral.Quote(program.DatabaseFolder)}; USE DrUalcman; CREATE TABLE Orders (Id NUMBER:0 PRIMARY KEY);"));
        Assert.True(create.Succeeded, create.Message);

        ThisCopyPageViewModel thisCopy = await program.OpenThisCopyPageAsync();

        Assert.Equal(CopyRecognitionState.NotASampleCopy, thisCopy.RecognizedCopy.State);
        Assert.Equal(RecognizedCopy.NOT_A_SAMPLE_COPY_TEXT, thisCopy.RecognizedCopy.Headline);
        Assert.Null(thisCopy.RecognizedCopy.Edition);
        Assert.Equal("DrUalcman does not have the tables of the model (Customers, ProductVariants missing).", thisCopy.RecognizedCopy.HowItWasRecognized);
        Assert.Empty(thisCopy.LockedParts);
        Assert.Empty(thisCopy.WorkRows);
        Assert.False(thisCopy.HasAutomation);
    }

    [Fact]
    public async Task Without_a_database_of_the_sample_no_copy_is_restored()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start();
        StatementOutcome create = await StatementRunner.RunShownAsync(program.Engine.Databases, new ShownStatement("Create a database",
            $"CREATE DATABASE Sales LOCATION {SqlTextLiteral.Quote(program.DatabaseFolder)};"));
        Assert.True(create.Succeeded, create.Message);
        try
        {
            ThisCopyPageViewModel thisCopy = await program.OpenThisCopyPageAsync();

            Assert.Equal(CopyRecognitionState.NoCopyRestored, thisCopy.RecognizedCopy.State);
            Assert.Equal(RecognizedCopy.NO_COPY_RESTORED_TEXT, thisCopy.RecognizedCopy.Headline);
            Assert.Empty(thisCopy.Databases);
        }
        finally
        {
            await StatementRunner.RunShownAsync(program.Engine.Databases, CopyStatements.Drop("Sales"));
        }
    }

    [Fact]
    public void The_pages_of_an_edition_are_shown_for_its_copy_and_the_later_ones_only()
    {
        ShowcasePageEntry pageOfMarea = new ShowcasePageEntry("Events", new ThisCopyPageViewModel(null!), SampleCopyEdition.Marea);
        ShowcasePageEntry pageOfEveryCopy = new ShowcasePageEntry("This copy", new ThisCopyPageViewModel(null!), null);

        Assert.False(pageOfMarea.IsShownFor(SampleCopyEdition.Remanso));
        Assert.True(pageOfMarea.IsShownFor(SampleCopyEdition.Marea));
        Assert.True(pageOfMarea.IsShownFor(SampleCopyEdition.Pleamar));
        Assert.False(pageOfMarea.IsShownFor(null));
        Assert.True(pageOfEveryCopy.IsShownFor(null));
    }

    [Fact]
    public void The_work_between_the_two_databases_is_the_table_of_MODEL()
    {
        string repositoryFolder = Generator.Options.RepositoryFolderLocator.FindFrom(AppContext.BaseDirectory)!;
        string[] modelLines = File.ReadAllLines(Path.Combine(repositoryFolder, "MODEL.md"));
        int headerIndex = Array.FindIndex(modelLines, line => line.StartsWith("| Work | Community | Remanso | Marea | Pleamar |", StringComparison.Ordinal));
        List<WorkBetweenDatabasesRow> rowsOfModel = modelLines.Skip(headerIndex + 2).TakeWhile(line => line.StartsWith('|'))
            .Select(line => line.Trim('|').Split('|').Select(cell => cell.Trim().Replace("`", string.Empty, StringComparison.Ordinal)).ToArray())
            .Select(cells => new WorkBetweenDatabasesRow(cells[0], cells[1], cells[2], cells[3], cells[4])).ToList();

        Assert.True(headerIndex >= 0);
        Assert.Equal(rowsOfModel, WorkBetweenDatabases.Rows);
    }
}
