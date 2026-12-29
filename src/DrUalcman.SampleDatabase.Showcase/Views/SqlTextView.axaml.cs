using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;

namespace DrUalcman.SampleDatabase.Showcase.Views;

public sealed partial class SqlTextView : UserControl
{
    public static readonly StyledProperty<string?> SqlProperty = AvaloniaProperty.Register<SqlTextView, string?>(nameof(Sql));

    public SqlTextView()
    {
        InitializeComponent();
    }

    public string? Sql
    {
        get => GetValue(SqlProperty);
        set => SetValue(SqlProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SqlProperty)
        {
            SqlText.Text = Sql;
        }
    }

    private async void OnCopyClick(object? sender, RoutedEventArgs routedEvent)
    {
        if (!string.IsNullOrEmpty(Sql) && TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard)
        {
            await clipboard.SetTextAsync(Sql);
        }
    }
}
