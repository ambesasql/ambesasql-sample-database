using DrUalcman.SampleDatabase.Showcase.Copies;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

public sealed class CopySelectionTests
{
    [Fact]
    public void The_files_of_a_paid_copy_are_restored_Store_first_whatever_the_order_chosen()
    {
        CopySelection selection = new CopySelection();
        selection.Add([@"C:\Downloads\DrUalcman-Marea-Warehouse.zip", @"C:\Downloads\drualcman-marea-store.ZIP"]);

        Assert.True(selection.CanBeRestored);
        Assert.Equal("Marea", selection.EditionName);
        Assert.Equal([SampleDatabaseNames.STORE, SampleDatabaseNames.WAREHOUSE], selection.Files.Select(file => file.DatabaseName));
    }

    [Fact]
    public void A_file_that_is_not_a_copy_is_refused_with_the_names_of_the_copies()
    {
        CopySelection selection = new CopySelection();
        selection.Add([@"C:\Downloads\backup.zip"]);

        Assert.False(selection.CanBeRestored);
        Assert.Equal("backup.zip is not a copy of the sample database: their names are DrUalcman-<Edition>-<Database>.zip.",
            Assert.Single(selection.Problems));
    }

    [Fact]
    public void Files_of_two_copies_are_refused()
    {
        CopySelection selection = new CopySelection();
        selection.Add([@"C:\Downloads\DrUalcman-Marea-Store.zip", @"C:\Downloads\DrUalcman-Remanso-Warehouse.zip"]);

        Assert.False(selection.CanBeRestored);
        Assert.Contains("different copies (Marea, Remanso)", Assert.Single(selection.Problems));
    }

    [Fact]
    public void Headquarters_is_refused_because_it_goes_on_a_second_server()
    {
        CopySelection selection = new CopySelection();
        selection.Add([@"C:\Downloads\DrUalcman-Pleamar-Store.zip", @"C:\Downloads\DrUalcman-Pleamar-Headquarters.zip"]);

        Assert.False(selection.CanBeRestored);
        Assert.StartsWith("Headquarters goes on a second AmbesaSQL® Server", Assert.Single(selection.Problems));
    }
}
