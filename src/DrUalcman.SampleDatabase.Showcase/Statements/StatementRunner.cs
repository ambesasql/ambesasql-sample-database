using System.Diagnostics;
using AmbesaSql.Entities.Exceptions;
using AmbesaSql.Entities.Interfaces.SQL;
using AmbesaSql.Entities.Sql;

namespace DrUalcman.SampleDatabase.Showcase.Statements;

public static class StatementRunner
{
    public const string CANCELLED_MESSAGE = "Cancelled: the engine stopped the statement and wrote nothing.";
    private const string QUERY_CANCELED_SQLSTATE = "57014";

    public static async Task<StatementOutcome> RunAsync(IAmbesaSqlDatabases databases, ShownStatement statement, string sqlToRun,
        object? parameters = null, CancellationToken cancellationToken = default)
    {
        Stopwatch elapsedTime = Stopwatch.StartNew();
        StatementOutcome outcome;
        try
        {
            await using IDatabaseSession session = await databases.OpenAsync();
            IReadOnlyList<SqlStatementResult> results = await session.ExecuteAsync(sqlToRun, parameters, cancellationToken);
            outcome = OutcomeOf(statement, results, elapsedTime.Elapsed);
        }
        catch (OperationCanceledException)
        {
            outcome = new StatementOutcome(statement, false, true, CANCELLED_MESSAGE, elapsedTime.Elapsed, null);
        }
        catch (AmbesaSqlException engineError)
        {
            bool cancelled = engineError.SqlState == QUERY_CANCELED_SQLSTATE;
            outcome = new StatementOutcome(statement, false, cancelled, engineError.Message, elapsedTime.Elapsed, null);
        }
        return outcome;
    }

    public static Task<StatementOutcome> RunShownAsync(IAmbesaSqlDatabases databases, ShownStatement statement, CancellationToken cancellationToken = default)
    {
        Task<StatementOutcome> running = RunAsync(databases, statement, statement.Sql, null, cancellationToken);
        return running;
    }

    private static StatementOutcome OutcomeOf(ShownStatement statement, IReadOnlyList<SqlStatementResult> results, TimeSpan elapsed)
    {
        SqlStatementResult? failedResult = results.FirstOrDefault(result => !result.Succeeded);
        bool succeeded = failedResult is null;
        bool cancelled = failedResult?.Error?.SqlState == QUERY_CANCELED_SQLSTATE;
        string message = string.Join(Environment.NewLine, results.Select(result => result.Message).Where(text => text.Length > 0));
        string? rowsJson = results.Count > 0 ? results[^1].RowsJson : null;
        StatementOutcome outcome = new StatementOutcome(statement, succeeded, cancelled, message, elapsed, rowsJson);
        return outcome;
    }
}
