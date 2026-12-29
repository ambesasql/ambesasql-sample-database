using DrUalcman.SampleDatabase.Showcase.Engines;

namespace DrUalcman.SampleDatabase.Showcase.TwoServers;

public sealed class HeadquartersServer : IAsyncDisposable
{
    public OpenedEngine? Engine { get; private set; }

    public bool HasHeadquarters { get; set; }

    public bool IsConnected => Engine is not null;

    public bool IsReady => Engine is not null && HasHeadquarters;

    public async Task ConnectToAsync(OpenedEngine engine)
    {
        await ForgetAsync();
        Engine = engine;
    }

    public async Task ForgetAsync()
    {
        if (Engine is not null)
        {
            OpenedEngine engine = Engine;
            Engine = null;
            HasHeadquarters = false;
            await engine.DisposeAsync();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await ForgetAsync();
    }
}
