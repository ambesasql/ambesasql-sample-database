using System.Globalization;

namespace DrUalcman.SampleDatabase.Showcase.Jobs;

public static class CatalogTime
{
    public static DateTimeOffset? Parse(string? catalogText)
    {
        DateTimeOffset? instant = null;
        if (!string.IsNullOrWhiteSpace(catalogText)
            && DateTimeOffset.TryParse(catalogText, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset parsedInstant))
        {
            instant = parsedInstant;
        }
        return instant;
    }

    public static string LocalText(DateTimeOffset? instant)
    {
        string text = instant is DateTimeOffset value
            ? value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
            : "—";
        return text;
    }

    public static string DurationText(TimeSpan duration)
    {
        TimeSpan positiveDuration = duration < TimeSpan.Zero ? TimeSpan.Zero : duration;
        string text = positiveDuration.TotalHours >= 1
            ? positiveDuration.ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture)
            : positiveDuration.ToString(@"m\:ss", CultureInfo.InvariantCulture);
        return text;
    }
}
