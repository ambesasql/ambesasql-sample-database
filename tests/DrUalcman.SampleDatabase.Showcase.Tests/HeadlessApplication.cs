using Avalonia;
using Avalonia.Headless;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

public static class HeadlessApplication
{
    public static AppBuilder BuildAvaloniaApp()
    {
        AppBuilder builder = AppBuilder.Configure<App>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
        return builder;
    }
}
