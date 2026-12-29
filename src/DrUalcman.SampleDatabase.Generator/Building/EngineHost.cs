using Microsoft.Extensions.DependencyInjection;

namespace DrUalcman.SampleDatabase.Generator.Building;

/// <summary>The embedded engine on disk, as any application uses it.</summary>
public static class EngineHost
{
    public static ServiceProvider Start()
    {
        ServiceCollection services = new ServiceCollection();
        services.AddAmbesaSql(options => options.UseDisk());
        ServiceProvider provider = services.BuildServiceProvider();
        return provider;
    }
}
