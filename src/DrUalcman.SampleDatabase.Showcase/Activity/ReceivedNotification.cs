namespace DrUalcman.SampleDatabase.Showcase.Activity;

public sealed record ReceivedNotification(DateTimeOffset ReceivedAt, string Database, string Channel, string Payload, bool IsEvent = false)
{
    public string ReceivedAtText => ReceivedAt.ToLocalTime().ToString("HH:mm:ss");

    public string KindText => IsEvent ? "event" : "NOTIFY";
}
