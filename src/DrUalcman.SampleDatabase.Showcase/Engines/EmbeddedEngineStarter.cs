using AmbesaSql.Entities.Interfaces.SQL;
using Microsoft.Extensions.DependencyInjection;

namespace DrUalcman.SampleDatabase.Showcase.Engines;

public static class EmbeddedEngineStarter
{
    public const string DISK_DESCRIPTION = "The engine in this program, on disk";
    public const string MEMORY_DESCRIPTION = "The engine in this program, in memory";

    public static OpenedEngine Start(EmbeddedEngineStorage storage)
    {
        ServiceCollection services = new ServiceCollection();
        if (storage == EmbeddedEngineStorage.Memory)
        {
            services.AddAmbesaSql(options => options.UseMemoryStorage().UseDotNetCryptography().UseDotNetRandomGenerator());
        }
        else
        {
            services.AddAmbesaSql(options => options.UseDisk());
        }
        ServiceProvider engineServices = services.BuildServiceProvider();
        string description = storage == EmbeddedEngineStorage.Memory ? MEMORY_DESCRIPTION : DISK_DESCRIPTION;
        OpenedEngine engine = new OpenedEngine(EngineMode.EngineInThisProgram, engineServices.GetRequiredService<IAmbesaSqlDatabases>(), description,
            engineServices, storage);
        return engine;
    }
}
