using DrUalcman.SampleDatabase.Showcase.Jobs;

namespace DrUalcman.SampleDatabase.Showcase.Events;

public sealed record EventLogEntry(string LoggedIn, DateTimeOffset? LoggedAt, string Action, string? EventName, string? SourceDatabase, string? LinkName,
    string? TargetDatabase, long? Hops, long? Attempts, string? Error)
{
    public string LoggedText => CatalogTime.LocalText(LoggedAt);

    public string Meaning => EventLogActions.MeaningOf(Action);

    public bool IsFailed => string.Equals(Action, EventLogActions.FAILED, StringComparison.OrdinalIgnoreCase);

    public string FromText => SourceDatabase ?? "—";

    public string LinkText => LinkName is null ? "—" : TargetDatabase is null ? LinkName : $"{TargetDatabase}.{LinkName}";

    public string ErrorText => Error ?? string.Empty;
}
