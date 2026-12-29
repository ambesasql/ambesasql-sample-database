using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using DrUalcman.SampleDatabase.Showcase.Dialogs;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.ViewModels;
using DrUalcman.SampleDatabase.Showcase.Views;

namespace DrUalcman.SampleDatabase.Showcase;

public sealed class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            MainWindow mainWindow = new MainWindow();
            ProgramDialogs dialogs = new ProgramDialogs(new StorageProviderFileChooser(mainWindow), new WindowConfirmationAsker(mainWindow));
            mainWindow.DataContext = new MainWindowViewModel(dialogs, EmbeddedEngineStarter.Start);
            desktop.MainWindow = mainWindow;
        }
        base.OnFrameworkInitializationCompleted();
    }
}
