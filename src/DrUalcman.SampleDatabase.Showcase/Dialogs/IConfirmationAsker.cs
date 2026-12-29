namespace DrUalcman.SampleDatabase.Showcase.Dialogs;

public interface IConfirmationAsker
{
    Task<bool> ConfirmAsync(string question, string whatHappens, string confirmButtonText);
}
