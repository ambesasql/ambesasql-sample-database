using System.Diagnostics;
using AmbesaSql.Entities.Exceptions;
using AmbesaSql.Entities.Interfaces.SQL;
using AmbesaSql.Entities.Sql;
using DrUalcman.SampleDatabase.Showcase.Encryption;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Activity;

public sealed class LiveActivityListener(IAmbesaSqlDatabases engineDatabases) : IAsyncDisposable
{
    private readonly CancellationTokenSource Disposing = new CancellationTokenSource();
    private IDatabaseSession? Session;
    private Task ReadingTheNotifications = Task.CompletedTask;

    public async Task<IReadOnlyList<StatementOutcome>> ListenAsync(IReadOnlyList<ShownStatement> listenStatements, object? passwordParameters = null)
    {
        List<StatementOutcome> outcomes = [];
        Session = await engineDatabases.OpenAsync();
        foreach (ShownStatement listenStatement in listenStatements)
        {
            object? parametersOfTheStatement = EncryptionStatements.UsesThePassword(listenStatement) ? passwordParameters : null;
            outcomes.Add(await RunOnTheSessionAsync(listenStatement, parametersOfTheStatement));
        }
        return outcomes;
    }

    public void StartReading(Action<Notification> received, Action<string?> endedByItself)
    {
        ReadingTheNotifications = ReadAsync(received, endedByItself);
    }

    private async Task ReadAsync(Action<Notification> received, Action<string?> endedByItself)
    {
        string? endingError = null;
        try
        {
            await foreach (Notification notification in Session!.ReadNotificationsAsync(Disposing.Token))
            {
                received(notification);
            }
        }
        catch (OperationCanceledException) when (Disposing.IsCancellationRequested)
        {
        }
        catch (AmbesaSqlException ended)
        {
            endingError = ended.Message;
        }
        if (!Disposing.IsCancellationRequested)
        {
            endedByItself(endingError);
        }
    }

    private async Task<StatementOutcome> RunOnTheSessionAsync(ShownStatement statement, object? parameters = null)
    {
        StatementOutcome outcome;
        Stopwatch elapsedTime = Stopwatch.StartNew();
        try
        {
            IReadOnlyList<SqlStatementResult> results = await Session!.ExecuteAsync(statement.Sql, parameters);
            SqlStatementResult? failedResult = results.FirstOrDefault(result => !result.Succeeded);
            string message = string.Join(Environment.NewLine, results.Select(result => result.Message).Where(text => text.Length > 0));
            outcome = new StatementOutcome(statement, failedResult is null, false, message, elapsedTime.Elapsed, null);
        }
        catch (AmbesaSqlException engineError)
        {
            outcome = new StatementOutcome(statement, false, false, engineError.Message, elapsedTime.Elapsed, null);
        }
        return outcome;
    }

    public async Task<StatementOutcome?> StopAsync()
    {
        StatementOutcome? unlistenOutcome = null;
        if (!Disposing.IsCancellationRequested)
        {
            if (Session is not null)
            {
                unlistenOutcome = await RunOnTheSessionAsync(ActivityStatements.StopListening);
            }
            await Disposing.CancelAsync();
            await ReadingTheNotifications;
            if (Session is not null)
            {
                await DisposeTheSessionAsync(Session);
                Session = null;
            }
        }
        return unlistenOutcome;
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
        Disposing.Dispose();
    }

    private static async Task DisposeTheSessionAsync(IDatabaseSession session)
    {
        try
        {
            await session.DisposeAsync();
        }
        catch (AmbesaSqlException)
        {
            // A session whose connection already ended has nothing left to close.
        }
    }
}
