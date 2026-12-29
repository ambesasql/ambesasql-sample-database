using Avalonia;

namespace DrUalcman.SampleDatabase.Showcase;

internal static class Program
{
    [STAThread]
    public static void Main(string[] arguments)
    {
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(arguments);
    }

    public static AppBuilder BuildAvaloniaApp()
    {
        AppBuilder builder = AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace();
        return builder;
    }
}
