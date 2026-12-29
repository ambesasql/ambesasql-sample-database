using DrUalcman.SampleDatabase.Generator.Building;
using DrUalcman.SampleDatabase.Generator.Options;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

public sealed class CommunityCopyFiles : IAsyncLifetime
{
    public string OutputFolder { get; private set; } = string.Empty;

    public IReadOnlyList<string> Files { get; private set; } = [];

    public async Task InitializeAsync()
    {
        OutputFolder = SmallCopyBuilder.NewTemporaryFolder();
        Files = await SmallCopyBuilder.BuildAsync(SampleEdition.Community, null, OutputFolder);
    }

    public Task DisposeAsync()
    {
        FolderRemover.RemoveIfExists(OutputFolder);
        return Task.CompletedTask;
    }
}
