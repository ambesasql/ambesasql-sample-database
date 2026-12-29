using DrUalcman.SampleDatabase.Generator.Building;
using DrUalcman.SampleDatabase.Generator.Options;
using DrUalcman.SampleDatabase.Showcase.Copies;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

public abstract class PaidCopyFiles(SampleEdition edition, string licenseVariable) : IAsyncLifetime
{
    public string OutputFolder { get; private set; } = string.Empty;

    public IReadOnlyList<string> Files { get; private set; } = [];

    public IReadOnlyList<string> FilesForThisProgram => Files.Where(file => SampleCopyFileName.Parse(file)?.DatabaseName != SampleDatabaseNames.HEADQUARTERS).ToList();

    public string? LicenseFile { get; } = Environment.GetEnvironmentVariable(licenseVariable);

    public async Task InitializeAsync()
    {
        if (!string.IsNullOrWhiteSpace(LicenseFile))
        {
            OutputFolder = SmallCopyBuilder.NewTemporaryFolder();
            Files = await SmallCopyBuilder.BuildAsync(edition, LicenseFile, OutputFolder);
        }
    }

    public Task DisposeAsync()
    {
        if (OutputFolder.Length > 0)
        {
            FolderRemover.RemoveIfExists(OutputFolder);
        }
        return Task.CompletedTask;
    }
}
