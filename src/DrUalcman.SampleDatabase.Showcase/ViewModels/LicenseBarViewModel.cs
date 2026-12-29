using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DrUalcman.SampleDatabase.Showcase.Dialogs;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.Licensing;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.ViewModels;

public sealed partial class LicenseBarViewModel(OpenedEngine engine, IFileChooser fileChooser, Func<StatementOutcome, Task> statementRan,
    Func<Task> licenseChanged)
    : ObservableObject
{
    [ObservableProperty]
    private string licenseSummary = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLicenseAttention))]
    private string? licenseAttention;

    public const string HOW_THE_SERVER_GETS_ITS_LICENSE = "On a server, this program installs no license: whoever runs the server installs it, " +
        "with AmbesaSql.Server license install <file>.ambesalic on its machine, or as dominus with ALTER SYSTEM SET LICENSE from AmbesaSQL® Portunus. " +
        "It counts at once for every database of the server.";

    public const string NOTHING_WRITTEN_EXPLANATION = "Write the license, or the whole statement ALTER SYSTEM SET LICENSE = '<the license>', first.";

    public const string WRITTEN_STATEMENT_EXPLANATION = "Paste the license as it came (the text of the .ambesalic file or of the mail), " +
        "and this program runs ALTER SYSTEM SET LICENSE = @license with it; or write the whole statement ALTER SYSTEM SET LICENSE = '...', " +
        "and it runs as written. Nothing else runs here: any other text is given to the engine as a license, and the engine rejects it with its message.";

    [ObservableProperty]
    private bool writesTheLicenseStatement;

    [ObservableProperty]
    private string writtenLicenseStatement = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWrittenStatementProblem))]
    private string? writtenStatementProblem;

    public bool HasWrittenStatementProblem => !string.IsNullOrEmpty(WrittenStatementProblem);

    public string WrittenStatementExplanation => WRITTEN_STATEMENT_EXPLANATION;

    public string EngineDescription => engine.Description;

    public bool InstallsLicenses => engine.Mode == EngineMode.EngineInThisProgram;

    public bool ExplainsHowTheServerGetsItsLicense => !InstallsLicenses;

    public string HowTheServerGetsItsLicense => HOW_THE_SERVER_GETS_ITS_LICENSE;

    public bool HasLicenseAttention => !string.IsNullOrEmpty(LicenseAttention);

    public RunningLicense? License { get; private set; }

    public async Task RefreshAsync()
    {
        License = await RunningLicenseReader.ReadAsync(engine.Databases);
        LicenseSummary = License.Summary;
        LicenseAttention = License.Attention;
    }

    [RelayCommand]
    private async Task InstallLicenseAsync()
    {
        if (InstallsLicenses)
        {
            string? licenseFilePath = await fileChooser.ChooseLicenseFileAsync();
            if (licenseFilePath is not null)
            {
                await InstallLicenseFromAsync(licenseFilePath);
            }
        }
    }

    public async Task InstallLicenseFromAsync(string licenseFilePath)
    {
        StatementOutcome outcome = await LicenseInstallerWithSql.InstallAsync(engine.Databases, licenseFilePath);
        await LicenseStatementRanAsync(outcome);
    }

    [RelayCommand]
    private void WriteTheLicenseStatement()
    {
        WrittenLicenseStatement = string.Empty;
        WrittenStatementProblem = null;
        WritesTheLicenseStatement = InstallsLicenses;
    }

    [RelayCommand]
    private void CloseTheWrittenLicenseStatement()
    {
        WritesTheLicenseStatement = false;
        WrittenStatementProblem = null;
    }

    [RelayCommand]
    public async Task RunTheWrittenLicenseStatementAsync()
    {
        if (!InstallsLicenses)
        {
            WrittenStatementProblem = HOW_THE_SERVER_GETS_ITS_LICENSE;
        }
        else if (!string.IsNullOrWhiteSpace(WrittenLicenseStatement))
        {
            WrittenStatementProblem = null;
            StatementOutcome outcome = await LicenseInstallerWithSql.InstallWrittenAsync(engine.Databases, WrittenLicenseStatement);
            if (outcome.Succeeded)
            {
                WritesTheLicenseStatement = false;
            }
            else
            {
                WrittenStatementProblem = outcome.Message;
            }
            await LicenseStatementRanAsync(outcome);
        }
        else
        {
            WrittenStatementProblem = NOTHING_WRITTEN_EXPLANATION;
        }
    }

    private async Task LicenseStatementRanAsync(StatementOutcome outcome)
    {
        await statementRan(outcome);
        await RefreshAsync();
        await licenseChanged();
    }
}
