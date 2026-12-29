using Avalonia.Controls;
using DrUalcman.SampleDatabase.Showcase.Dialogs;

namespace DrUalcman.SampleDatabase.Showcase.Views;

public sealed class WindowConfirmationAsker(Window owner) : IConfirmationAsker
{
    public async Task<bool> ConfirmAsync(string question, string whatHappens, string confirmButtonText)
    {
        ConfirmationWindow confirmationWindow = new ConfirmationWindow(question, whatHappens, confirmButtonText);
        bool confirmed = await confirmationWindow.ShowDialog<bool>(owner);
        return confirmed;
    }
}
