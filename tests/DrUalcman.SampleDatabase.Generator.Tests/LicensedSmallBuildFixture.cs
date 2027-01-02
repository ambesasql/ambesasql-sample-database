using DrUalcman.SampleDatabase.Generator.Building;
using DrUalcman.SampleDatabase.Generator.Options;
using DrUalcman.SampleDatabase.Generator.Schema;
using Microsoft.Extensions.DependencyInjection;

namespace DrUalcman.SampleDatabase.Generator.Tests;

/// <summary>
/// One build of a paid edition at the small scale, with the license that the variable names, in a folder of its own; without the variable
/// nothing is built and its tests are skipped. The databases are dropped, the folder removed and the license taken away at the end.
/// </summary>
public abstract class LicensedSmallBuildFixture(SampleEdition edition, string licenseVariable) : IAsyncLifetime
{
    public ServiceProvider EngineServices { get; private set; } = null!;

    public GeneratorOptions Options { get; private set; } = null!;

    public IReadOnlyList<DatabaseBuildReport> Reports { get; private set; } = [];

    public bool IsBuilt { get; private set; }

    public async Task InitializeAsync()
    {
        string? licenseFile = Environment.GetEnvironmentVariable(licenseVariable);
        if (!string.IsNullOrWhiteSpace(licenseFile))
        {
            LicenseInstaller.Install(licenseFile);
            string repositoryFolder = RepositoryFolderLocator.FindFrom(AppContext.BaseDirectory)
                ?? throw new InvalidOperationException("The tests run inside the repository.");
            string outputFolder = Path.Combine(Path.GetTempPath(), "DrUalcman.SampleDatabase.Tests", Guid.NewGuid().ToString("N"));
            Options = new GeneratorOptions(edition, licenseFile, SampleScale.Small, repositoryFolder, outputFolder);
            EngineServices = EngineHost.Start();
            Reports = FinishedCopies.AreTested
                ? FinishedCopies.ReportsFor(edition)
                : await new SampleDatabaseBuilder(EngineServices, TextWriter.Null).BuildAsync(Options);
            IsBuilt = true;
        }
    }

    public async Task DisposeAsync()
    {
        if (IsBuilt)
        {
            using (IServiceScope engineScope = EngineServices.CreateScope())
            {
                SqlScriptRunner runner = new SqlScriptRunner(engineScope.ServiceProvider.GetRequiredService<AmbesaSql.Entities.Interfaces.SQL.ISqlExecutor>());
                foreach (SampleDatabasePlan databasePlan in EditionDatabasePlans.For(edition))
                {
                    await runner.RunAsync($"DROP DATABASE IF EXISTS {databasePlan.DatabaseName}", "Dropping a database of the tests");
                }
            }
            await EngineServices.DisposeAsync();
            FolderRemover.RemoveIfExists(Options.OutputFolder);
            LicenseInstaller.Install(null);
        }
    }
}
