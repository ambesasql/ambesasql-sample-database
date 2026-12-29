namespace DrUalcman.SampleDatabase.Showcase.Recognition;

public sealed record CatalogEventLink(string Name, string Status, string? SourceServer)
{
    public bool IsNotLicensed => Status == CatalogStatus.NOT_LICENSED;

    public bool ComesFromAnotherServer => !string.IsNullOrEmpty(SourceServer);
}
