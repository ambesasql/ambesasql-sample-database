namespace DrUalcman.SampleDatabase.Showcase.TwoServers;

public sealed record TournamentEntryToMake(long TournamentId, string TournamentName, long AthleteId, long? ClubId, long CategoryId, string CategoryCode,
    decimal Fee);
