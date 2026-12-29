using Avalonia.Controls;
using Avalonia.Interactivity;

namespace DrUalcman.SampleDatabase.Showcase.Views;

public sealed partial class ConfirmationWindow : Window
{
    public ConfirmationWindow()
    {
        InitializeComponent();
    }

    public ConfirmationWindow(string question, string whatHappens, string confirmButtonText) : this()
    {
        QuestionText.Text = question;
        WhatHappensText.Text = whatHappens;
        ConfirmButton.Content = confirmButtonText;
    }

    private void OnConfirmClick(object? sender, RoutedEventArgs routedEvent)
    {
        Close(true);
    }

    private void OnCancelClick(object? sender, RoutedEventArgs routedEvent)
    {
        Close(false);
    }
}
