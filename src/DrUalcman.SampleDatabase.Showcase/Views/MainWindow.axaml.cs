using Avalonia.Controls;
using DrUalcman.SampleDatabase.Showcase.ViewModels;

namespace DrUalcman.SampleDatabase.Showcase.Views;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Closed += OnClosed;
    }

    private async void OnClosed(object? sender, EventArgs closedEvent)
    {
        if (DataContext is MainWindowViewModel mainWindowViewModel)
        {
            await mainWindowViewModel.DisposeAsync();
        }
    }
}
