using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.Licensing;
using DrUalcman.SampleDatabase.Showcase.Statements;
using DrUalcman.SampleDatabase.Showcase.ViewModels;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

[Collection(CommunityCopyCollection.NAME)]
public sealed class MemoryEngineTests(CommunityCopyFiles communityCopy)
{
    [Fact]
    public async Task The_start_page_restores_the_copy_of_Community_in_memory_without_LOCATION_and_writes_nothing_in_the_folder()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start(storage: EmbeddedEngineStorage.Memory);
        MainWindowViewModel mainWindow = new MainWindowViewModel(program.Dialogs, _ => program.Engine);
        StartViewModel startPage = Assert.IsType<StartViewModel>(mainWindow.CurrentPage);

        startPage.KeepsDatabasesInMemory = true;
        await startPage.UseTheEngineInThisProgramCommand.ExecuteAsync(null);
        CopyPageViewModel copyPage = mainWindow.RestorePage!;
        copyPage.DatabaseFolder = program.DatabaseFolder;
        copyPage.ChooseCopyFilesFrom(communityCopy.Files);
        await copyPage.RestoreSelectedCopyAsync();

        Assert.Equal(EmbeddedEngineStarter.MEMORY_DESCRIPTION, mainWindow.LicenseBar!.EngineDescription);
        Assert.True(copyPage.RestoresInMemory);
        Assert.False(copyPage.RestoresOnDisk);
        StatementOutcome restore = Assert.Single(mainWindow.StatementsThatRan, outcome => outcome.Statement.Sql.StartsWith("RESTORE", StringComparison.Ordinal));
        Assert.Equal($"RESTORE DATABASE DrUalcman FROM '{communityCopy.Files[0]}';", restore.Statement.Sql);
        Assert.True(restore.Succeeded, restore.Message);
        Assert.False(restore.HasWarning, restore.Message);
        Assert.Equal(SampleCopyEdition.Community, mainWindow.ThisCopyPage!.RecognizedCopy.Edition);
        Assert.False(Directory.Exists(Path.Combine(program.DatabaseFolder, "drualcman")));
        Assert.Empty(copyPage.UnregisteredDatabaseNames);
    }

    [Fact]
    public async Task The_engine_on_disk_installs_no_license_of_its_own_when_it_starts()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start();

        StatementOutcome? installed = await MemoryEngineLicense.InstallTheLicenseSavedOnDiskAsync(program.Engine);

        Assert.Null(installed);
    }

    [FactWithLicense(RemansoCopyFiles.LICENSE_VARIABLE)]
    public async Task The_engine_in_memory_installs_the_license_saved_on_disk_when_it_starts()
    {
        string licenseFile = Environment.GetEnvironmentVariable(RemansoCopyFiles.LICENSE_VARIABLE)!;
        await using ProgramUnderTest program = ProgramUnderTest.Start(licenseFile, EmbeddedEngineStorage.Memory);

        StatementOutcome? installed = await MemoryEngineLicense.InstallTheLicenseSavedOnDiskAsync(program.Engine);
        RunningLicense license = await RunningLicenseReader.ReadAsync(program.Engine.Databases);

        Assert.NotNull(installed);
        Assert.True(installed.Succeeded, installed.Message);
        Assert.Equal("REMANSO", license.Edition);
        Assert.DoesNotContain(File.ReadAllText(licenseFile).Trim(), installed.Statement.Sql);
    }
}
