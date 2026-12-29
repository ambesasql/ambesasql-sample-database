using AmbesaSql.Entities.Interfaces.SQL;
using DrUalcman.SampleDatabase.Generator.Building;
using DrUalcman.SampleDatabase.Generator.Options;
using DrUalcman.SampleDatabase.Generator.Schema;
using Microsoft.Extensions.DependencyInjection;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

public static class SmallCopyBuilder
{
    public static string NewTemporaryFolder()
    {
        string folder = Path.Combine(Path.GetTempPath(), "DrUalcman.SampleDatabase.Showcase.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        return folder;
    }

    public static async Task<IReadOnlyList<string>> BuildAsync(SampleEdition edition, string? licenseFile, string outputFolder)
    {
        LicenseInstaller.Install(licenseFile);
        string repositoryFolder = RepositoryFolderLocator.FindFrom(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests run inside the repository.");
        GeneratorOptions options = new GeneratorOptions(edition, licenseFile, SampleScale.Small, repositoryFolder, outputFolder);
        List<string> copyFiles = [];
        await using (ServiceProvider engineServices = EngineHost.Start())
        {
            IReadOnlyList<DatabaseBuildReport> reports = await new SampleDatabaseBuilder(engineServices, TextWriter.Null).BuildAsync(options);
            copyFiles.AddRange(reports.Select(report => report.BackupFile));
            using IServiceScope engineScope = engineServices.CreateScope();
            SqlScriptRunner runner = new SqlScriptRunner(engineScope.ServiceProvider.GetRequiredService<ISqlExecutor>());
            foreach (SampleDatabasePlan databasePlan in EditionDatabasePlans.For(edition))
            {
                await runner.RunAsync($"DROP DATABASE IF EXISTS {databasePlan.DatabaseName}", "Dropping a built database of the tests");
            }
        }
        LicenseInstaller.Install(null);
        return copyFiles;
    }
}
