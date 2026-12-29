using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Statements;
using DrUalcman.SampleDatabase.Showcase.ViewModels;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

[Collection(CommunityCopyCollection.NAME)]
public sealed class CommunityCopyRestoreTests(CommunityCopyFiles copy)
{
    [Fact]
    public async Task The_copy_of_Community_is_restored_in_the_chosen_folder_without_a_warning_and_shows_the_SQL_it_ran()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start();
        CopyPageViewModel copyPage = await program.OpenCopyPageAsync();
        copyPage.ChooseCopyFilesFrom(copy.Files);

        Assert.True(copyPage.CanRestore);
        Assert.Equal($"RESTORE DATABASE DrUalcman FROM '{copy.Files[0]}' LOCATION '{program.DatabaseFolder}';",
            Assert.Single(copyPage.PlannedStatements).Sql);
        await copyPage.RestoreSelectedCopyAsync();

        StatementOutcome restore = Assert.Single(program.StatementsThatRan);
        Assert.True(restore.Succeeded, restore.Message);
        Assert.False(restore.HasWarning, restore.Message);
        RestoredDatabase restored = Assert.Single(copyPage.RestoredDatabases);
        Assert.Equal(SampleDatabaseNames.COMMUNITY_DATABASE, restored.Name);
        Assert.Equal(Path.Combine(program.DatabaseFolder, "drualcman"), restored.Folder, ignoreCase: true);
        Assert.True(copyPage.HasRestoredCopy);
        Assert.False(copyPage.IsRestoring);
    }

    [Fact]
    public async Task A_copy_already_restored_opens_at_the_start_without_restoring_it_again()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start();
        SampleCopyFile copyFile = SampleCopyFileName.Parse(copy.Files[0])!;
        StatementOutcome restore = await StatementRunner.RunShownAsync(program.Engine.Databases, CopyStatements.Restore(copyFile, program.DatabaseFolder));
        Assert.True(restore.Succeeded, restore.Message);

        MainWindowViewModel mainWindow = new MainWindowViewModel(program.Dialogs, _ => program.Engine);
        await mainWindow.OpenEngineAsync(program.Engine);

        ThisCopyPageViewModel thisCopy = Assert.IsType<ThisCopyPageViewModel>(mainWindow.CurrentPage);
        Assert.Equal(SampleCopyEdition.Community, thisCopy.RecognizedCopy.Edition);
        Assert.Equal(SampleDatabaseNames.COMMUNITY_DATABASE, Assert.Single(mainWindow.RestorePage!.RestoredDatabases).Name);
        Assert.Empty(mainWindow.StatementsThatRan);
        Assert.Equal("AmbesaSQL® COMMUNITY (no license), 1 database", mainWindow.LicenseBar!.LicenseSummary);
    }

    [Fact]
    public async Task Restoring_another_copy_drops_the_one_restored_only_after_confirming()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start();
        CopyPageViewModel copyPage = await program.OpenCopyPageAsync();
        copyPage.ChooseCopyFilesFrom(copy.Files);
        await copyPage.RestoreSelectedCopyAsync();
        program.StatementsThatRan.Clear();

        program.ConfirmationAsker.Answer = false;
        await copyPage.RestoreCommand.ExecuteAsync(null);
        Assert.Equal("Drop DrUalcman?", Assert.Single(program.ConfirmationAsker.QuestionsAsked));
        Assert.Empty(program.StatementsThatRan);
        Assert.True(copyPage.HasRestoredCopy);

        program.ConfirmationAsker.Answer = true;
        await copyPage.RestoreCommand.ExecuteAsync(null);
        Assert.Collection(program.StatementsThatRan,
            drop => Assert.Equal("DROP DATABASE IF EXISTS DrUalcman;", drop.Statement.Sql),
            restore => Assert.StartsWith("RESTORE DATABASE DrUalcman FROM ", restore.Statement.Sql));
        Assert.All(program.StatementsThatRan, outcome => Assert.True(outcome.Succeeded, outcome.Message));
        Assert.True(copyPage.HasRestoredCopy);
    }

    [Fact]
    public async Task A_database_in_the_folder_that_the_engine_does_not_know_is_offered_and_adopted_with_FOR_ATTACH()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start();
        string firstFolder = Path.Combine(program.DatabaseFolder, "first");
        string secondFolder = Path.Combine(program.DatabaseFolder, "second");
        SampleCopyFile copyFile = SampleCopyFileName.Parse(copy.Files[0])!;
        Assert.True((await StatementRunner.RunShownAsync(program.Engine.Databases, CopyStatements.Restore(copyFile, firstFolder))).Succeeded);
        Assert.True((await StatementRunner.RunShownAsync(program.Engine.Databases,
            new ShownStatement("Close", "CLOSE DATABASE DrUalcman;"))).Succeeded);
        CopyFolder(Path.Combine(firstFolder, "drualcman"), Path.Combine(secondFolder, "drualcman"));
        Assert.True((await StatementRunner.RunShownAsync(program.Engine.Databases, CopyStatements.Drop(SampleDatabaseNames.COMMUNITY_DATABASE))).Succeeded);

        CopyPageViewModel copyPage = await program.OpenCopyPageAsync();
        copyPage.DatabaseFolder = secondFolder;
        await copyPage.LoadAsync();
        Assert.Equal(SampleDatabaseNames.COMMUNITY_DATABASE, Assert.Single(copyPage.UnregisteredDatabaseNames));
        Assert.False(copyPage.HasRestoredCopy);

        await copyPage.AdoptUnregisteredDatabasesCommand.ExecuteAsync(null);

        StatementOutcome adopt = Assert.Single(program.StatementsThatRan);
        Assert.Equal($"CREATE DATABASE DrUalcman LOCATION '{secondFolder}' FOR ATTACH;", adopt.Statement.Sql);
        Assert.True(adopt.Succeeded, adopt.Message);
        Assert.Equal(Path.Combine(secondFolder, "drualcman"), Assert.Single(copyPage.RestoredDatabases).Folder, ignoreCase: true);
        Assert.Empty(copyPage.UnregisteredDatabaseNames);
    }

    private static void CopyFolder(string sourceFolder, string targetFolder)
    {
        Directory.CreateDirectory(targetFolder);
        foreach (string sourceFile in Directory.EnumerateFiles(sourceFolder, "*", SearchOption.AllDirectories))
        {
            string targetFile = Path.Combine(targetFolder, Path.GetRelativePath(sourceFolder, sourceFile));
            Directory.CreateDirectory(Path.GetDirectoryName(targetFile)!);
            File.Copy(sourceFile, targetFile);
        }
    }
}
