using DrUalcman.SampleDatabase.Showcase.Recognition;

namespace DrUalcman.SampleDatabase.Showcase.Jobs;

public sealed record ShowcaseJob(string Database, string Name, string Schedule, string Status, DateTimeOffset? NextRun, DateTimeOffset? LastStarted,
    string? LastResult, string? LastError, string? Comment, string? Definition)
{
    public string? WhatCommunityDid => CommunityInsteadOfJobs.For(Name);

    public bool IsNotLicensed => Status == CatalogStatus.NOT_LICENSED;

    public bool IsTakeStock => string.Equals(Name, CommunityInsteadOfJobs.TAKE_STOCK_JOB, StringComparison.OrdinalIgnoreCase);

    public string NextRunText => IsNotLicensed ? "never: the license does not run it" : CatalogTime.LocalText(NextRun);

    public string LastRunText => LastStarted is null ? "not yet" : $"{CatalogTime.LocalText(LastStarted)}, {LastResult}";

    public string DatabaseAndName => $"{Database}.{Name}";
}
