using DrUalcman.SampleDatabase.Generator.Building;
using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Dialogs;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.Statements;
using DrUalcman.SampleDatabase.Showcase.ViewModels;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

public sealed class ProgramUnderTest : IAsyncDisposable
{
    private ProgramUnderTest(string? licenseFile, EmbeddedEngineStorage storage)
    {
        LicenseInstaller.Install(licenseFile);
        DatabaseFolder = SmallCopyBuilder.NewTemporaryFolder();
        Engine = EmbeddedEngineStarter.Start(storage);
        Dialogs = new ProgramDialogs(FileChooser, ConfirmationAsker);
    }

    public OpenedEngine Engine { get; }

    public string DatabaseFolder { get; }

    public string? FolderOfTheRestore => Engine.KeepsDatabasesInMemory ? null : DatabaseFolder;

    public FakeFileChooser FileChooser { get; } = new FakeFileChooser();

    public FakeConfirmationAsker ConfirmationAsker { get; } = new FakeConfirmationAsker();

    public ProgramDialogs Dialogs { get; }

    public List<StatementOutcome> StatementsThatRan { get; } = [];

    public static ProgramUnderTest Start(string? licenseFile = null, EmbeddedEngineStorage storage = EmbeddedEngineStorage.Disk)
    {
        ProgramUnderTest program = new ProgramUnderTest(licenseFile, storage);
        return program;
    }

    public async Task<CopyPageViewModel> OpenCopyPageAsync()
    {
        CopyPageViewModel copyPage = new CopyPageViewModel(Engine, Dialogs, RecordAsync, CopyChangedAsync) { DatabaseFolder = DatabaseFolder };
        await copyPage.LoadAsync();
        return copyPage;
    }

    public async Task<ThisCopyPageViewModel> OpenThisCopyPageAsync()
    {
        ThisCopyPageViewModel thisCopyPage = new ThisCopyPageViewModel(Engine);
        await thisCopyPage.LoadAsync();
        return thisCopyPage;
    }

    public async Task RestoreAsync(IEnumerable<string> copyFiles)
    {
        foreach (string copyFile in copyFiles)
        {
            SampleCopyFile sampleCopyFile = SampleCopyFileName.Parse(copyFile)!;
            await RecordAsync(await StatementRunner.RunShownAsync(Engine.Databases, CopyStatements.Restore(sampleCopyFile, FolderOfTheRestore)));
        }
    }

    public Task CopyChangedAsync()
    {
        return Task.CompletedTask;
    }

    public Task RecordAsync(StatementOutcome outcome)
    {
        StatementsThatRan.Add(outcome);
        return Task.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        foreach (string databaseName in SampleDatabaseNames.All)
        {
            await StatementRunner.RunShownAsync(Engine.Databases, CopyStatements.Drop(databaseName));
        }
        await Engine.DisposeAsync();
        LicenseInstaller.Install(null);
        FolderRemover.RemoveIfExists(DatabaseFolder);
    }
}
