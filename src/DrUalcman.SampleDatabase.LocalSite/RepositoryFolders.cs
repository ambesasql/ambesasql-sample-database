namespace DrUalcman.SampleDatabase.LocalSite;

public sealed class RepositoryFolders(string root)
{
    private const string SOLUTION_FILE = "AmbesaSql.SampleDatabase.slnx";

    public string Site => Path.Combine(root, "site");

    public static RepositoryFolders Find(string startFolder)
    {
        DirectoryInfo? folder = new(startFolder);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, SOLUTION_FILE)))
        {
            folder = folder.Parent;
        }

        if (folder is null)
        {
            throw new DirectoryNotFoundException($"{SOLUTION_FILE} was not found above {startFolder}.");
        }

        return new RepositoryFolders(folder.FullName);
    }
}
