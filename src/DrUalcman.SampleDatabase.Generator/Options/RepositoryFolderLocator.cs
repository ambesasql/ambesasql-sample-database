namespace DrUalcman.SampleDatabase.Generator.Options;

/// <summary>The folder of the repository: the first one, from a start folder upwards, that holds the solution file.</summary>
public static class RepositoryFolderLocator
{
    public const string SOLUTION_FILE_NAME = "AmbesaSql.SampleDatabase.slnx";

    public static string? FindFrom(string startFolder)
    {
        string? repositoryFolder = null;
        DirectoryInfo? candidateFolder = new DirectoryInfo(startFolder);
        while (candidateFolder is not null && repositoryFolder is null)
        {
            if (File.Exists(Path.Combine(candidateFolder.FullName, SOLUTION_FILE_NAME)))
            {
                repositoryFolder = candidateFolder.FullName;
            }
            candidateFolder = candidateFolder.Parent;
        }
        return repositoryFolder;
    }
}
