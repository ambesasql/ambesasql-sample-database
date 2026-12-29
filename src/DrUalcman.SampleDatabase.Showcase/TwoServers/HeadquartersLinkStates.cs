namespace DrUalcman.SampleDatabase.Showcase.TwoServers;

public static class HeadquartersLinkStates
{
    public static string MeaningOf(string status)
    {
        string meaning = status.ToUpperInvariant() switch
        {
            "CONNECTED" => "Subscribed to the server of Store: its events arrive as they are sent.",
            "WAITING" => "It does not reach the server of Store yet, and tries again at 1 s, 5 s, 30 s and then every 30 s.",
            "REFUSED" => "The server of Store does not accept its key, or has no GRANT for it: run the GRANT of Store.Server.sql there.",
            "PAUSED" => "The queue of Headquarters is full: Store sends the same event again when there is room, and skips nothing.",
            "NO SERVER" => "As it comes in the copy, from 'store-server:7151': create it again with the address of the server of Store.",
            "NO EVENT" => "Store dropped the event, took away the GRANT or dropped its database.",
            "NOT LICENSED" => "One of the two servers is not Pleamar: events between servers are of AmbesaSQL® Pleamar.",
            _ => string.Empty
        };
        return meaning;
    }
}
