namespace DrUalcman.SampleDatabase.Showcase.Copies;

public sealed record SampleCopyFile(string FilePath, string EditionName, string DatabaseName)
{
    public string FileName => Path.GetFileName(FilePath);
}
