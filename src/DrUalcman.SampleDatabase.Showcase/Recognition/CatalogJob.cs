namespace DrUalcman.SampleDatabase.Showcase.Recognition;

public sealed record CatalogJob(string Name, string JobType, string Status, string? Definition)
{
    public const string USER_JOB_TYPE = "USER";
    public const string TTL_JOB_TYPE = "TTL";

    public bool IsUserJob => JobType == USER_JOB_TYPE;

    public bool IsNotLicensed => Status == CatalogStatus.NOT_LICENSED;

    public bool MakesBackups => Definition is not null && Definition.Contains("BACKUP DATABASE", StringComparison.OrdinalIgnoreCase);
}
