namespace DrUalcman.SampleDatabase.Showcase.Copies;

public sealed class CopySelection
{
    private readonly List<SampleCopyFile> SelectedFiles = [];
    private readonly List<string> RefusedFiles = [];

    public IReadOnlyList<SampleCopyFile> Files => SelectedFiles.OrderBy(file => SampleDatabaseNames.RestoreOrderOf(file.DatabaseName)).ToList();

    public IReadOnlyList<string> Problems
    {
        get
        {
            List<string> problems = [.. RefusedFiles];
            List<string> editionNames = SelectedFiles.Select(file => file.EditionName).Distinct().ToList();
            if (editionNames.Count > 1)
            {
                problems.Add($"The files are of different copies ({string.Join(", ", editionNames)}): choose the files of one copy.");
            }
            if (SelectedFiles.Any(file => file.DatabaseName == SampleDatabaseNames.HEADQUARTERS))
            {
                problems.Add($"{SampleDatabaseNames.HEADQUARTERS} goes on a second AmbesaSQL® Server, never next to Store: with the copy of Pleamar " +
                    $"on a server, the screen «{SampleDatabaseNames.HEADQUARTERS}» connects to the second one and restores it there.");
            }
            return problems;
        }
    }

    public bool CanBeRestored => SelectedFiles.Count > 0 && Problems.Count == 0;

    public string? EditionName => SelectedFiles.Select(file => file.EditionName).Distinct().Count() == 1 ? SelectedFiles[0].EditionName : null;

    public void Add(IEnumerable<string> filePaths)
    {
        foreach (string filePath in filePaths)
        {
            SampleCopyFile? copyFile = SampleCopyFileName.Parse(filePath);
            if (copyFile is null)
            {
                RefusedFiles.Add($"{Path.GetFileName(filePath)} is not a copy of the sample database: their names are DrUalcman-<Edition>-<Database>.zip.");
            }
            else
            {
                SelectedFiles.RemoveAll(file => file.DatabaseName == copyFile.DatabaseName);
                SelectedFiles.Add(copyFile);
            }
        }
    }

    public void Clear()
    {
        SelectedFiles.Clear();
        RefusedFiles.Clear();
    }
}
