namespace DrUalcman.SampleDatabase.Showcase.Events;

public static class EventLogActions
{
    public const string FAILED = "FAILED";
    public const string DONE = "DONE";

    private static readonly Dictionary<string, string> MeaningOfEachAction = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["SENT"] = "Handed to the link",
        ["RETRY"] = "Not handed over yet: it is tried again",
        ["DOWN"] = "The link is down: the event waits in the queue",
        ["DISCARDED"] = "Discarded: the link, or its GRANT, no longer exists",
        ["PURGED"] = "Taken out of the queue with PURGE EVENT QUEUE",
        ["HOPS_EXCEEDED"] = "Not sent: it would pass 33 hops",
        ["NOT_LICENSED"] = "Not sent: the license running does not run events",
        ["QUEUE_FULL"] = "Skipped: the queue for the other server reached EVENT_QUEUE_LIMIT",
        ["PAUSED"] = "Paused: the target has no room yet",
        ["RECEIVED"] = "Received: it waits for the logic of the link",
        [DONE] = "The logic of the link ended",
        [FAILED] = "The logic of the link failed and was undone",
        ["WAITING"] = "The link does not receive yet: its event, its database or its server is not there",
        ["CONNECTED"] = "The link of another server connected",
        ["REFUSED"] = "The source does not accept the key of the link",
        ["SKIPPED"] = "The source skipped events because of EVENT_QUEUE_LIMIT: how many, in ERROR",
        ["DUPLICATE"] = "Brought again by a connector: confirmed without keeping it twice",
        ["ALERT"] = "An alert of a queue between servers"
    };

    public static string MeaningOf(string action)
    {
        string meaning = MeaningOfEachAction.GetValueOrDefault(action, string.Empty);
        return meaning;
    }
}
