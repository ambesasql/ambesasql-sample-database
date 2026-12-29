using DrUalcman.SampleDatabase.Showcase.Copies;

namespace DrUalcman.SampleDatabase.Showcase.Licensing;

public static class EditionTrialLink
{
    public const string TRIAL_PAGE = "https://ambesasql.com/dashboard/licenses?trial=";

    public static string For(SampleCopyEdition edition)
    {
        string trialLink = TRIAL_PAGE + edition.ToString().ToLowerInvariant();
        return trialLink;
    }
}
