using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Encryption;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.Recognition;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.ViewModels;

public sealed partial class StorePasswordViewModel(OpenedEngine engine, StorePassword password, Func<CopyCatalog?> catalogOfTheCopy,
    Func<StatementOutcome, Task> statementRan, Func<Task> passwordChanged) : ObservableObject
{
    public const string ASKED_TEXT =
        "Store has an encryption key. Its encrypted tables, and LISTEN on Store, need its password in every session that uses them: give it here. " +
        "This program keeps it only while it is open, never on disk, never in what ran: it goes as the parameter @password. Without it, the rest " +
        "of Store works as always. The password of the sample is in the guide to import it, on the site of the sample.";
    public const string GIVEN_TEXT =
        "The password of Store is given: every session of this program gives it with ALTER DATABASE Store OPEN KEY @password before it needs it. " +
        "It is forgotten when the program closes or the copy changes.";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GiveThePasswordCommand))]
    private string passwordText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAnswer))]
    private string answer = string.Empty;

    public StorePassword Password { get; } = password;

    public string AskedText => ASKED_TEXT;

    public string GivenText => GIVEN_TEXT;

    public bool HasAnswer => Answer.Length > 0;

    public bool StoreNeedsAPassword
    {
        get
        {
            DatabaseCatalog? store = catalogOfTheCopy()?.Database(SampleDatabaseNames.STORE);
            bool needsAPassword = store is not null && store.HasEncryptionKey && store.CatalogIsReadable;
            return needsAPassword;
        }
    }

    public bool IsAsked => StoreNeedsAPassword && !Password.IsGiven;

    public bool IsGiven => StoreNeedsAPassword && Password.IsGiven;

    public void Refresh()
    {
        OnPropertyChanged(nameof(StoreNeedsAPassword));
        OnPropertyChanged(nameof(IsAsked));
        OnPropertyChanged(nameof(IsGiven));
    }

    public void ForgetWithoutTelling()
    {
        Password.Forget();
        Answer = string.Empty;
        Refresh();
    }

    [RelayCommand(CanExecute = nameof(CanGiveThePassword))]
    public async Task GiveThePasswordAsync()
    {
        string candidate = PasswordText;
        PasswordText = string.Empty;
        ShownStatement openKey = EncryptionStatements.OpenKey(SampleDatabaseNames.STORE);
        StatementOutcome outcome = await StatementRunner.RunAsync(engine.Databases, openKey, openKey.Sql, StorePassword.ParametersWith(candidate));
        await statementRan(outcome);
        if (outcome.Succeeded)
        {
            Password.Remember(candidate);
            Answer = string.Empty;
            Refresh();
            await passwordChanged();
        }
        else
        {
            Answer = outcome.Message;
        }
    }

    [RelayCommand]
    public async Task ForgetThePasswordAsync()
    {
        ForgetWithoutTelling();
        await passwordChanged();
    }

    private bool CanGiveThePassword()
    {
        bool canGive = PasswordText.Length > 0;
        return canGive;
    }
}
