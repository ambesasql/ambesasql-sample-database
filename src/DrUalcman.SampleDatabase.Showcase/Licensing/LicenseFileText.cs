namespace DrUalcman.SampleDatabase.Showcase.Licensing;

public static class LicenseFileText
{
    public const string LICENSE_FILE_EXTENSION = ".ambesalic";
    private const string REVOKED_SERIALS_PREFIX = "REVOKED ";

    public static string Read(string licenseFilePath)
    {
        string fileText = File.ReadAllText(licenseFilePath).TrimStart('﻿');
        IEnumerable<string> licenseLines = fileText.ReplaceLineEndings("\n").Split('\n')
            .Where(line => !line.StartsWith(REVOKED_SERIALS_PREFIX, StringComparison.OrdinalIgnoreCase));
        string licenseText = string.Concat(licenseLines).Trim();
        return licenseText;
    }
}
