namespace DrUalcman.SampleDatabase.Showcase.Licensing;

public sealed record RunningLicense(string Edition, string? Status, string? ExpiresOn, int? MaxDatabases, string? RequestCode, string? Warning,
    string? EngineMode, string? FileName)
{
    public const string ACTIVATED_STATUS = "ACTIVATED";
    public const string NOT_ACTIVATED_STATUS = "NOT ACTIVATED";

    public string EditionName => Edition.Length == 0 ? Edition : Edition[..1].ToUpperInvariant() + Edition[1..].ToLowerInvariant();

    public string Summary
    {
        get
        {
            string databases = MaxDatabases is null ? "any number of databases" : MaxDatabases == 1 ? "1 database" : $"{MaxDatabases} databases";
            string state = Status is null ? "no license" : Status.ToLowerInvariant();
            string expiry = ExpiresOn is null ? string.Empty : $", until {ExpiresOn}";
            string summary = $"AmbesaSQL® {Edition} ({state}{expiry}), {databases}";
            return summary;
        }
    }

    public string? Attention
    {
        get
        {
            string? attention = Warning;
            if (Status == NOT_ACTIVATED_STATUS && RequestCode is not null)
            {
                attention = $"Not activated on this machine: activate it with the request code {RequestCode} at ambesasql.com.";
            }
            return attention;
        }
    }
}
