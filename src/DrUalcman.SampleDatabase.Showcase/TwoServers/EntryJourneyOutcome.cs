namespace DrUalcman.SampleDatabase.Showcase.TwoServers;

public sealed record EntryJourneyOutcome(TournamentEntryToMake? Entry, bool Entered, long? EntriesBefore, long? EntriesAfter)
{
    public bool ReachedHeadquarters => EntriesAfter is long after && after > (EntriesBefore ?? 0);
}
