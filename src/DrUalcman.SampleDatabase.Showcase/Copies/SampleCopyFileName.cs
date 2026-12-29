using System.Text.RegularExpressions;

namespace DrUalcman.SampleDatabase.Showcase.Copies;

public static partial class SampleCopyFileName
{
    public static IReadOnlyList<string> EditionNames { get; } = ["Community", "Remanso", "Marea", "Pleamar"];

    public static SampleCopyFile? Parse(string filePath)
    {
        SampleCopyFile? copyFile = null;
        Match nameParts = CopyFileNamePattern().Match(Path.GetFileName(filePath));
        if (nameParts.Success)
        {
            string editionName = EditionNames.First(name => string.Equals(name, nameParts.Groups["edition"].Value, StringComparison.OrdinalIgnoreCase));
            string databaseName = SampleDatabaseNames.Canonical(nameParts.Groups["database"].Value)!;
            copyFile = new SampleCopyFile(filePath, editionName, databaseName);
        }
        return copyFile;
    }

    [GeneratedRegex(@"^DrUalcman-(?<edition>Community|Remanso|Marea|Pleamar)-(?<database>DrUalcman|Store|Warehouse|Headquarters)\.zip$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CopyFileNamePattern();
}
