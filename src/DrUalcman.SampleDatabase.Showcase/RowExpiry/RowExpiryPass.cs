using System.Globalization;
using DrUalcman.SampleDatabase.Showcase.Jobs;

namespace DrUalcman.SampleDatabase.Showcase.RowExpiry;

public sealed record RowExpiryPass(DateTimeOffset? StartedAt, DateTimeOffset? EndedAt, string Result, long? RowsAffected, long? SkippedRows, string? Error)
{
    public string StartedText => CatalogTime.LocalText(StartedAt);

    public string TookText => StartedAt is DateTimeOffset started && EndedAt is DateTimeOffset ended
        ? (ended - started).TotalSeconds.ToString("0.000", CultureInfo.InvariantCulture) + " s"
        : "—";

    public string RowsText => RowsAffected?.ToString("N0", CultureInfo.InvariantCulture) ?? "—";

    public string SkippedRowsText => SkippedRows?.ToString("N0", CultureInfo.InvariantCulture) ?? "—";

    public string ErrorText => Error ?? string.Empty;
}
