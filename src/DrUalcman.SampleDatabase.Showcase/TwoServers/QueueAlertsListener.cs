using AmbesaSql.Entities.Sql;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Encryption;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.TwoServers;

public sealed class QueueAlertsListener : IAsyncDisposable
{
    private readonly List<LiveActivityListener> Listeners = [];

    public static ShownStatement ListenOnStore(bool givesThePassword)
    {
        string sql = (givesThePassword ? EncryptionStatements.OpenKeyLine(SampleDatabaseNames.STORE) + Environment.NewLine : string.Empty) +
            ActivityStatements.InDatabase(SampleDatabaseNames.STORE, $"LISTEN {TwoServersStatements.ALERT_CHANNEL};");
        ShownStatement statement = new ShownStatement(
            TwoServersStatements.ON_THE_SERVER_OF_STORE + $"listen to {TwoServersStatements.ALERT_CHANNEL}, where the server tells how its queue for " +
            "Headquarters is", sql);
        return statement;
    }

    public async Task<IReadOnlyList<StatementOutcome>> ListenAsync(OpenedEngine serverOfStore, object? passwordOfStore, OpenedEngine serverOfHeadquarters,
        Action<Notification> received)
    {
        List<StatementOutcome> outcomes = [];
        LiveActivityListener onStore = new LiveActivityListener(serverOfStore.Databases);
        Listeners.Add(onStore);
        outcomes.AddRange(await onStore.ListenAsync([ListenOnStore(passwordOfStore is not null)], passwordOfStore));
        LiveActivityListener onHeadquarters = new LiveActivityListener(serverOfHeadquarters.Databases);
        Listeners.Add(onHeadquarters);
        outcomes.AddRange(await onHeadquarters.ListenAsync([TwoServersStatements.ListenToTheAlertsOfHeadquarters]));
        if (outcomes[0].Succeeded)
        {
            onStore.StartReading(received, _ => { });
        }
        if (outcomes[^1].Succeeded)
        {
            onHeadquarters.StartReading(received, _ => { });
        }
        return outcomes;
    }

    public async Task StopAsync()
    {
        foreach (LiveActivityListener listener in Listeners)
        {
            await listener.DisposeAsync();
        }
        Listeners.Clear();
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
    }
}
