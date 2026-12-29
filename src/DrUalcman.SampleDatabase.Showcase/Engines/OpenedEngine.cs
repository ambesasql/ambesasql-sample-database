using AmbesaSql.Entities.Interfaces.SQL;

namespace DrUalcman.SampleDatabase.Showcase.Engines;

public sealed class OpenedEngine(EngineMode mode, IAmbesaSqlDatabases databases, string description, IAsyncDisposable? resourceOwnedByTheEngine,
    EmbeddedEngineStorage? storageOfTheEmbeddedEngine, ConnectedServer? server = null)
    : IAsyncDisposable
{
    public EngineMode Mode { get; } = mode;

    public IAmbesaSqlDatabases Databases { get; } = databases;

    public string Description { get; } = description;

    public EmbeddedEngineStorage? StorageOfTheEmbeddedEngine { get; } = storageOfTheEmbeddedEngine;

    public ConnectedServer? Server { get; } = server;

    public bool IsOnAServer => Mode == EngineMode.AmbesaSqlServer;

    public bool RestoresOnTheServer => IsOnAServer && Server?.IsDominus == true;

    public bool RestoresCopies => Mode == EngineMode.EngineInThisProgram || RestoresOnTheServer;

    public bool KeepsDatabasesInMemory => StorageOfTheEmbeddedEngine == EmbeddedEngineStorage.Memory;

    public async ValueTask DisposeAsync()
    {
        if (resourceOwnedByTheEngine is not null)
        {
            await resourceOwnedByTheEngine.DisposeAsync();
        }
    }
}
