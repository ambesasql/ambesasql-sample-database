using Avalonia.Controls;
using Avalonia.Platform.Storage;
using DrUalcman.SampleDatabase.Showcase.Dialogs;
using DrUalcman.SampleDatabase.Showcase.Licensing;

namespace DrUalcman.SampleDatabase.Showcase.Views;

public sealed class StorageProviderFileChooser(TopLevel window) : IFileChooser
{
    private static readonly FilePickerFileType LicenseFiles = new FilePickerFileType("AmbesaSQL® license") { Patterns = ["*" + LicenseFileText.LICENSE_FILE_EXTENSION] };
    private static readonly FilePickerFileType CopyFiles = new FilePickerFileType("Copy of the sample database") { Patterns = ["DrUalcman-*.zip"] };

    public async Task<string?> ChooseLicenseFileAsync()
    {
        IReadOnlyList<IStorageFile> files = await window.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choose the license (.ambesalic) of the edition or of its trial",
            FileTypeFilter = [LicenseFiles]
        });
        string? licenseFilePath = files.Count > 0 ? files[0].TryGetLocalPath() : null;
        return licenseFilePath;
    }

    public async Task<IReadOnlyList<string>> ChooseCopyFilesAsync()
    {
        IReadOnlyList<IStorageFile> files = await window.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choose the .zip files of the copy (Store and Warehouse go together)",
            AllowMultiple = true,
            FileTypeFilter = [CopyFiles]
        });
        List<string> filePaths = files.Select(file => file.TryGetLocalPath()).OfType<string>().ToList();
        return filePaths;
    }

    public async Task<string?> ChooseFolderAsync(string startingFolder)
    {
        IStorageFolder? startingStorageFolder = Directory.Exists(startingFolder) ? await window.StorageProvider.TryGetFolderFromPathAsync(startingFolder) : null;
        IReadOnlyList<IStorageFolder> folders = await window.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Choose the folder of the databases",
            SuggestedStartLocation = startingStorageFolder
        });
        string? folderPath = folders.Count > 0 ? folders[0].TryGetLocalPath() : null;
        return folderPath;
    }
}
