using DrUalcman.SampleDatabase.Generator.Building;
using DrUalcman.SampleDatabase.Generator.Options;
using Microsoft.Extensions.DependencyInjection;

namespace DrUalcman.SampleDatabase.Generator.Tests;

/// <summary>
/// One build of Community at the small scale, without a license, in a folder of its own, for every test that reads it: the engine of a
/// process is one, and a build takes about twenty seconds. The database is dropped and its folder removed at the end.
/// </summary>
public sealed class CommunitySmallBuildFixture : IAsyncLifetime
{
    public ServiceProvider EngineServices { get; private set; } = null!;

    public GeneratorOptions Options { get; private set; } = null!;

    public IReadOnlyList<DatabaseBuildReport> Reports { get; private set; } = [];

    public async Task InitializeAsync()
    {
        LicenseInstaller.Install(null);
        string repositoryFolder = RepositoryFolderLocator.FindFrom(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests run inside the repository.");
        string outputFolder = Path.Combine(Path.GetTempPath(), "DrUalcman.SampleDatabase.Tests", Guid.NewGuid().ToString("N"));
        Options = new GeneratorOptions(SampleEdition.Community, null, SampleScale.Small, repositoryFolder, outputFolder);
        EngineServices = EngineHost.Start();
        Reports = FinishedCopies.AreTested
            ? FinishedCopies.ReportsFor(SampleEdition.Community)
            : await new SampleDatabaseBuilder(EngineServices, TextWriter.Null).BuildAsync(Options);
    }

    public async Task DisposeAsync()
    {
        using (IServiceScope engineScope = EngineServices.CreateScope())
        {
            SqlScriptRunner runner = new SqlScriptRunner(engineScope.ServiceProvider.GetRequiredService<AmbesaSql.Entities.Interfaces.SQL.ISqlExecutor>());
            await runner.RunAsync($"DROP DATABASE IF EXISTS {Schema.EditionDatabasePlans.COMMUNITY_DATABASE_NAME}", "Dropping the database of the tests");
        }
        await EngineServices.DisposeAsync();
        FolderRemover.RemoveIfExists(Options.OutputFolder);
    }
}
