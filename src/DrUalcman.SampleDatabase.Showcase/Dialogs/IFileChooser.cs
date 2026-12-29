namespace DrUalcman.SampleDatabase.Showcase.Dialogs;

public interface IFileChooser
{
    Task<string?> ChooseLicenseFileAsync();

    Task<IReadOnlyList<string>> ChooseCopyFilesAsync();

    Task<string?> ChooseFolderAsync(string startingFolder);
}
