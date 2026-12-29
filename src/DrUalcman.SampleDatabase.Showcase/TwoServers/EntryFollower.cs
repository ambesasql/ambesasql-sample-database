using System.Text.Json;
using AmbesaSql.Entities.Interfaces.SQL;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.TwoServers;

public sealed class EntryFollower(IAmbesaSqlDatabases serverOfStore, IAmbesaSqlDatabases serverOfHeadquarters, Random random)
{
    public const int MAX_ATTEMPTS = 30;
    public static readonly TimeSpan EventPatience = TimeSpan.FromSeconds(90);
    private static readonly TimeSpan ReadInterval = TimeSpan.FromSeconds(1);

    public async Task<AthleteSearch> FindAnAthleteWhoFitsAsync(Func<StatementOutcome, Task> statementRan)
    {
        TournamentEntryToMake? entry = null;
        string? failure = null;
        StatementOutcome keysOutcome = await StatementRunner.RunShownAsync(serverOfStore, TwoServersStatements.TournamentAndLastCustomer);
        await statementRan(keysOutcome);
        JsonElement? keys = FirstRowOf(keysOutcome);
        long? tournamentId = keys is JsonElement keysRow ? JsonRows.IntegerOf(keysRow, "Tournament") : null;
        long? lastCustomer = keys is JsonElement keysRowAgain ? JsonRows.IntegerOf(keysRowAgain, "LastCustomer") : null;
        if (tournamentId is null || lastCustomer is null)
        {
            failure = keysOutcome.Succeeded ? "Store has no tournament or no customer." : keysOutcome.Message;
        }
        int attempt = 0;
        while (entry is null && failure is null && attempt < MAX_ATTEMPTS)
        {
            long customerId = random.NextInt64(1, lastCustomer!.Value + 1);
            StatementOutcome athleteOutcome = await StatementRunner.RunShownAsync(serverOfStore,
                TwoServersStatements.AthleteWhoFits(tournamentId!.Value, customerId));
            JsonElement? athlete = FirstRowOf(athleteOutcome);
            if (!athleteOutcome.Succeeded)
            {
                await statementRan(athleteOutcome);
                failure = athleteOutcome.Message;
            }
            else if (athlete is JsonElement athleteRow && JsonRows.IntegerOf(athleteRow, "Category") is long categoryId)
            {
                await statementRan(athleteOutcome);
                entry = new TournamentEntryToMake(tournamentId.Value, JsonRows.TextOf(athleteRow, "TournamentName") ?? string.Empty, customerId,
                    JsonRows.IntegerOf(athleteRow, "Club"), categoryId, JsonRows.TextOf(athleteRow, "CategoryCode") ?? string.Empty,
                    JsonRows.DecimalOf(athleteRow, "Fee") ?? 0m);
            }
            attempt++;
        }
        if (entry is null && failure is null)
        {
            failure = $"No customer who fits a category and is not entered yet was found in {MAX_ATTEMPTS} tries.";
        }
        AthleteSearch search = new AthleteSearch(entry, failure);
        return search;
    }

    public async Task<StatementOutcome> ReadSummaryAsync(TournamentEntryToMake entry)
    {
        StatementOutcome summary = await StatementRunner.RunShownAsync(serverOfHeadquarters, TwoServersStatements.SummaryOf(entry.TournamentName, entry.CategoryCode));
        return summary;
    }

    public async Task<StatementOutcome> EnterAsync(TournamentEntryToMake entry)
    {
        StatementOutcome entered = await StatementRunner.RunShownAsync(serverOfStore, TwoServersStatements.EnterTheAthlete(entry));
        return entered;
    }

    public async Task<StatementOutcome?> WaitForTheSummaryAsync(TournamentEntryToMake entry, long? entriesBefore, CancellationToken stopWaiting)
    {
        DateTime giveUpAt = DateTime.UtcNow + EventPatience;
        StatementOutcome? found = null;
        while (found is null && DateTime.UtcNow < giveUpAt && !stopWaiting.IsCancellationRequested)
        {
            StatementOutcome summary = await ReadSummaryAsync(entry);
            long? entries = EntriesIn(summary);
            if (!summary.Succeeded || (entries is long entriesNow && entriesNow > (entriesBefore ?? 0)))
            {
                found = summary;
            }
            else
            {
                await WaitAsync(stopWaiting);
            }
        }
        return found;
    }

    public static long? EntriesIn(StatementOutcome summary)
    {
        JsonElement? row = FirstRowOf(summary);
        long? entries = row is JsonElement summaryRow ? JsonRows.IntegerOf(summaryRow, "Entries") : null;
        return entries;
    }

    private static JsonElement? FirstRowOf(StatementOutcome outcome)
    {
        IReadOnlyList<JsonElement> rows = outcome.Succeeded ? JsonRows.Of(outcome.RowsJson) : [];
        JsonElement? firstRow = rows.Count > 0 ? rows[0] : null;
        return firstRow;
    }

    private static async Task WaitAsync(CancellationToken stopWaiting)
    {
        try
        {
            await Task.Delay(ReadInterval, stopWaiting);
        }
        catch (OperationCanceledException) when (stopWaiting.IsCancellationRequested)
        {
        }
    }
}
