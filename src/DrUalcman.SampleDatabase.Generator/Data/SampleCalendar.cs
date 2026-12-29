namespace DrUalcman.SampleDatabase.Generator.Data;

/// <summary>
/// The days of the history, fixed so that the data is the same whatever day it is built: the company opens in 2019, and the data ends on
/// the last day of November 2026. Instants are written with the offset their city had on that day.
/// </summary>
public static class SampleCalendar
{
    public static DateOnly CompanyFoundedOn { get; } = new DateOnly(2019, 3, 1);

    public static DateOnly LastDay { get; } = new DateOnly(2026, 11, 30);

    private static readonly Dictionary<string, TimeZoneInfo> TimeZonesById = new Dictionary<string, TimeZoneInfo>();

    public static DateTimeOffset InstantIn(string timeZoneId, DateOnly day, TimeOnly time)
    {
        if (!TimeZonesById.TryGetValue(timeZoneId, out TimeZoneInfo? timeZone))
        {
            timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            TimeZonesById[timeZoneId] = timeZone;
        }
        DateTime localTime = day.ToDateTime(time, DateTimeKind.Unspecified);
        if (timeZone.IsInvalidTime(localTime))
        {
            localTime = localTime.AddHours(1);
        }
        DateTimeOffset instant = new DateTimeOffset(localTime, timeZone.GetUtcOffset(localTime));
        return instant;
    }
}
