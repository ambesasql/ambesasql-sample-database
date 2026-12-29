using System.Globalization;

namespace DrUalcman.SampleDatabase.Showcase.Jobs;

public sealed record JobRun(DateTimeOffset? StartedAt, DateTimeOffset? EndedAt, string Result, long? Attempt, long? RowsAffected, string? Error)
{
    public const string OK_RESULT = "OK";

    public bool Succeeded => Result == OK_RESULT;

    public string StartedText => CatalogTime.LocalText(StartedAt);

    public string TookText => StartedAt is DateTimeOffset started && EndedAt is DateTimeOffset ended
        ? (ended - started).TotalSeconds.ToString("0.000", CultureInfo.InvariantCulture) + " s"
        : "—";

    public string RowsText => RowsAffected?.ToString(CultureInfo.InvariantCulture) ?? "—";

    public string ErrorText => Error ?? string.Empty;
}
