namespace DrUalcman.SampleDatabase.Showcase.Recognition;

public sealed record CatalogEvent(string Name, string Status)
{
    public bool IsNotLicensed => Status == CatalogStatus.NOT_LICENSED;
}
