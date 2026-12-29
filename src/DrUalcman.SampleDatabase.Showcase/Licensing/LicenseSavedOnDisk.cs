namespace DrUalcman.SampleDatabase.Showcase.Licensing;

public static class LicenseSavedOnDisk
{
    public const string CONFIGURATION_FOLDER_NAME = "Configuration";

    public static string ConfigurationFolder => Path.Combine(AppContext.BaseDirectory, CONFIGURATION_FOLDER_NAME);

    public static string? FindNewestLicenseFile()
    {
        string? newestLicenseFile = null;
        if (Directory.Exists(ConfigurationFolder))
        {
            newestLicenseFile = Directory.GetFiles(ConfigurationFolder, "*" + LicenseFileText.LICENSE_FILE_EXTENSION)
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .FirstOrDefault();
        }
        return newestLicenseFile;
    }
}
