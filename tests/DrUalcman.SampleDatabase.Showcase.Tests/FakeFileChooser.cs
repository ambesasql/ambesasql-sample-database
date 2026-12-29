using DrUalcman.SampleDatabase.Showcase.Dialogs;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

public sealed class FakeFileChooser : IFileChooser
{
    public string? LicenseFileToChoose { get; set; }

    public IReadOnlyList<string> CopyFilesToChoose { get; set; } = [];

    public string? FolderToChoose { get; set; }

    public Task<string?> ChooseLicenseFileAsync()
    {
        return Task.FromResult(LicenseFileToChoose);
    }

    public Task<IReadOnlyList<string>> ChooseCopyFilesAsync()
    {
        return Task.FromResult(CopyFilesToChoose);
    }

    public Task<string?> ChooseFolderAsync(string startingFolder)
    {
        return Task.FromResult(FolderToChoose);
    }
}
