using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Statements;
using DrUalcman.SampleDatabase.Showcase.ViewModels;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

[Collection(MareaCopyCollection.NAME)]
public sealed class MareaCopyRestoreTests(MareaCopyFiles copy)
{
    [FactWithLicense(MareaCopyFiles.LICENSE_VARIABLE)]
    public async Task With_the_license_of_Marea_both_databases_of_its_copy_are_restored_without_a_warning()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start(copy.LicenseFile);
        CopyPageViewModel copyPage = await program.OpenCopyPageAsync();
        copyPage.ChooseCopyFilesFrom(copy.Files);

        await copyPage.RestoreSelectedCopyAsync();

        Assert.Collection(program.StatementsThatRan,
            store => Assert.StartsWith("RESTORE DATABASE Store FROM ", store.Statement.Sql),
            warehouse => Assert.StartsWith("RESTORE DATABASE Warehouse FROM ", warehouse.Statement.Sql));
        Assert.All(program.StatementsThatRan, outcome => Assert.True(outcome.Succeeded && !outcome.HasWarning, outcome.Message));
        Assert.Equal([SampleDatabaseNames.STORE, SampleDatabaseNames.WAREHOUSE], copyPage.RestoredDatabases.Select(database => database.Name));
    }

    [FactWithLicense(MareaCopyFiles.LICENSE_VARIABLE)]
    public async Task Choosing_Store_and_then_Warehouse_adds_Warehouse_to_the_copy_without_dropping_Store_nor_asking()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start(copy.LicenseFile);
        CopyPageViewModel copyPage = await program.OpenCopyPageAsync();
        copyPage.ChooseCopyFilesFrom(copy.Files.Where(file => Path.GetFileName(file).Contains(SampleDatabaseNames.STORE, StringComparison.OrdinalIgnoreCase)));
        await copyPage.RestoreCommand.ExecuteAsync(null);
        copyPage.ChooseCopyFilesFrom(copy.Files.Where(file => Path.GetFileName(file).Contains(SampleDatabaseNames.WAREHOUSE, StringComparison.OrdinalIgnoreCase)));

        Assert.True(copyPage.CompletesTheRestoredCopy);
        Assert.StartsWith("Adds Warehouse to the copy restored now", copyPage.WhatTheRestoreDoes);
        await copyPage.RestoreCommand.ExecuteAsync(null);

        Assert.Empty(program.ConfirmationAsker.QuestionsAsked);
        Assert.Collection(program.StatementsThatRan,
            store => Assert.StartsWith("RESTORE DATABASE Store FROM ", store.Statement.Sql),
            warehouse => Assert.StartsWith("RESTORE DATABASE Warehouse FROM ", warehouse.Statement.Sql));
        Assert.All(program.StatementsThatRan, outcome => Assert.True(outcome.Succeeded, outcome.Message));
        Assert.Equal([SampleDatabaseNames.STORE, SampleDatabaseNames.WAREHOUSE], copyPage.RestoredDatabases.Select(database => database.Name));
    }

    [FactWithLicense(MareaCopyFiles.LICENSE_VARIABLE)]
    public async Task Choosing_a_database_already_restored_asks_before_dropping_the_copy()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start(copy.LicenseFile);
        CopyPageViewModel copyPage = await program.OpenCopyPageAsync();
        copyPage.ChooseCopyFilesFrom(copy.Files.Where(file => Path.GetFileName(file).Contains(SampleDatabaseNames.STORE, StringComparison.OrdinalIgnoreCase)));
        await copyPage.RestoreCommand.ExecuteAsync(null);
        program.ConfirmationAsker.Answer = false;

        Assert.False(copyPage.CompletesTheRestoredCopy);
        await copyPage.RestoreCommand.ExecuteAsync(null);

        Assert.Equal("Drop Store?", Assert.Single(program.ConfirmationAsker.QuestionsAsked));
        Assert.Single(program.StatementsThatRan);
        Assert.Equal(SampleDatabaseNames.STORE, Assert.Single(copyPage.RestoredDatabases).Name);
    }

    [FactWithLicense(MareaCopyFiles.LICENSE_VARIABLE)]
    public async Task Cancelling_while_Store_is_restored_does_not_start_Warehouse()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start(copy.LicenseFile);
        CopyPageViewModel copyPage = await program.OpenCopyPageAsync();
        copyPage.ChooseCopyFilesFrom(copy.Files);

        Task restoring = copyPage.RestoreSelectedCopyAsync();
        await Task.Delay(TimeSpan.FromMilliseconds(300));
        copyPage.CancelRestoreCommand.Execute(null);
        await restoring;

        StatementOutcome store = Assert.Single(program.StatementsThatRan);
        Assert.StartsWith("RESTORE DATABASE Store FROM ", store.Statement.Sql);
        Assert.True(store.Cancelled, store.Message);
        Assert.Empty(copyPage.RestoredDatabases);
        Assert.Equal(CopyPageViewModel.RESTORE_CANCELLED_TEXT, copyPage.RestoringNow);
    }

    [FactWithLicense(MareaCopyFiles.LICENSE_VARIABLE)]
    public async Task Without_a_license_Store_is_restored_with_the_warning_of_the_engine_and_Warehouse_does_not_fit()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start();
        CopyPageViewModel copyPage = await program.OpenCopyPageAsync();
        copyPage.ChooseCopyFilesFrom(copy.Files);

        await copyPage.RestoreSelectedCopyAsync();

        Assert.Collection(program.StatementsThatRan,
            store =>
            {
                Assert.True(store.Succeeded, store.Message);
                Assert.True(store.HasWarning, store.Message);
                Assert.Contains("will not run", store.Message);
            },
            warehouse =>
            {
                Assert.False(warehouse.Succeeded);
                Assert.False(warehouse.Cancelled);
                Assert.Contains("COMMUNITY", warehouse.Message, StringComparison.OrdinalIgnoreCase);
            });
        Assert.Equal(SampleDatabaseNames.STORE, Assert.Single(copyPage.RestoredDatabases).Name);
    }

    [FactWithLicense(MareaCopyFiles.LICENSE_VARIABLE)]
    public async Task A_license_is_installed_with_ALTER_SYSTEM_SET_LICENSE_without_showing_its_text()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start();
        LicenseBarViewModel licenseBar = new LicenseBarViewModel(program.Engine, program.FileChooser, program.RecordAsync, program.CopyChangedAsync);
        await licenseBar.RefreshAsync();
        Assert.Equal("COMMUNITY", licenseBar.License!.Edition);
        program.FileChooser.LicenseFileToChoose = copy.LicenseFile;

        await licenseBar.InstallLicenseCommand.ExecuteAsync(null);

        StatementOutcome install = Assert.Single(program.StatementsThatRan);
        Assert.True(install.Succeeded, install.Message);
        Assert.EndsWith("ALTER SYSTEM SET LICENSE = @license;", install.Statement.Sql);
        Assert.DoesNotContain(Licensing.LicenseFileText.Read(copy.LicenseFile!), install.Statement.Sql);
        Assert.Equal("MAREA", licenseBar.License.Edition);
        Assert.StartsWith("AmbesaSQL® MAREA (", licenseBar.LicenseSummary);
    }

    [FactWithLicense(MareaCopyFiles.LICENSE_VARIABLE)]
    public async Task A_license_written_alone_or_as_the_whole_statement_is_installed_and_anything_else_shows_the_error_of_the_engine()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start();
        LicenseBarViewModel licenseBar = new LicenseBarViewModel(program.Engine, program.FileChooser, program.RecordAsync, program.CopyChangedAsync);
        await licenseBar.RefreshAsync();
        string mareaLicense = Licensing.LicenseFileText.Read(copy.LicenseFile!);
        Assert.True(licenseBar.InstallsLicenses);
        Assert.False(licenseBar.ExplainsHowTheServerGetsItsLicense);

        licenseBar.WriteTheLicenseStatementCommand.Execute(null);
        await licenseBar.RunTheWrittenLicenseStatementAsync();
        Assert.Equal(LicenseBarViewModel.NOTHING_WRITTEN_EXPLANATION, licenseBar.WrittenStatementProblem);
        licenseBar.WrittenLicenseStatement = "NOT-A-LICENSE";
        await licenseBar.RunTheWrittenLicenseStatementAsync();
        Assert.True(licenseBar.HasWrittenStatementProblem);
        Assert.True(licenseBar.WritesTheLicenseStatement);
        Assert.Equal("COMMUNITY", licenseBar.License!.Edition);
        licenseBar.WrittenLicenseStatement = mareaLicense;
        await licenseBar.RunTheWrittenLicenseStatementAsync();
        Assert.False(licenseBar.WritesTheLicenseStatement, licenseBar.WrittenStatementProblem);
        Assert.Equal("MAREA", licenseBar.License!.Edition);
        licenseBar.WriteTheLicenseStatementCommand.Execute(null);
        licenseBar.WrittenLicenseStatement = $"alter system  set license = '{mareaLicense}';";
        await licenseBar.RunTheWrittenLicenseStatementAsync();

        Assert.False(licenseBar.WritesTheLicenseStatement, licenseBar.WrittenStatementProblem);
        Assert.Equal("MAREA", licenseBar.License!.Edition);
        Assert.DoesNotContain(mareaLicense, program.StatementsThatRan[1].Statement.Sql);
    }
}
