namespace DrUalcman.SampleDatabase.Generator.Building;

/// <summary>
/// Puts the license of the edition being built where the embedded engine reads it, the folder Configuration next to the generator, before
/// the engine starts; without one, the folder keeps no license and the engine is Community.
/// </summary>
public static class LicenseInstaller
{
    public const string LICENSE_FILE_PATTERN = "*.ambesalic";

    public static string ConfigurationFolder => Path.Combine(AppContext.BaseDirectory, "Configuration");

    public static void Install(string? licenseFile)
    {
        Directory.CreateDirectory(ConfigurationFolder);
        foreach (string installedLicenseFile in Directory.GetFiles(ConfigurationFolder, LICENSE_FILE_PATTERN))
        {
            File.Delete(installedLicenseFile);
        }
        if (licenseFile is not null)
        {
            File.Copy(licenseFile, Path.Combine(ConfigurationFolder, Path.GetFileName(licenseFile)));
        }
    }
}
