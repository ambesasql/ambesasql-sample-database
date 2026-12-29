using System.Globalization;

namespace DrUalcman.SampleDatabase.Showcase.TwoServers;

public sealed record HeadquartersLink(string Name, string? SourceServer, string? SourceDatabase, string? SourceEvent, string Status, long? Received)
{
    public const string CONNECTED = "CONNECTED";
    public const string REFUSED = "REFUSED";

    public bool IsConnected => string.Equals(Status, CONNECTED, StringComparison.OrdinalIgnoreCase);

    public bool IsSettled => IsConnected || string.Equals(Status, REFUSED, StringComparison.OrdinalIgnoreCase);

    public string FromText => $"{SourceDatabase}.{SourceEvent} on {SourceServer ?? "—"}";

    public string ReceivedText => Received?.ToString(CultureInfo.InvariantCulture) ?? "—";

    public string Meaning => HeadquartersLinkStates.MeaningOf(Status);
}
