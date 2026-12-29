namespace DrUalcman.SampleDatabase.Generator.Options;

/// <summary>
/// What one run of the generator builds: the edition, the license it is built with (none for Community), the scale of the data, the folder
/// of the repository (where the schema scripts are) and the output folder, with the databases under build/&lt;edition&gt; and the copies
/// under downloads/&lt;edition&gt;.
/// </summary>
public sealed record GeneratorOptions(SampleEdition Edition, string? LicenseFile, SampleScale Scale, string RepositoryFolder, string OutputFolder)
{
    public string SqlFolder => Path.Combine(RepositoryFolder, "sql");

    public string EditionFolderName => Edition.ToString().ToLowerInvariant();

    public string BuildFolder => Path.Combine(OutputFolder, "build", EditionFolderName);

    public string DownloadsFolder => Path.Combine(OutputFolder, "downloads", EditionFolderName);
}
