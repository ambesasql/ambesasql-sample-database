namespace DrUalcman.SampleDatabase.Showcase.Encryption;

public sealed class StorePassword
{
    private string? PasswordGivenWhileTheProgramRuns;

    public bool IsGiven => PasswordGivenWhileTheProgramRuns is not null;

    public object? Parameters => PasswordGivenWhileTheProgramRuns is null ? null : ParametersWith(PasswordGivenWhileTheProgramRuns);

    public static object ParametersWith(string password)
    {
        object parameters = new { password };
        return parameters;
    }

    public void Remember(string password)
    {
        PasswordGivenWhileTheProgramRuns = password;
    }

    public void Forget()
    {
        PasswordGivenWhileTheProgramRuns = null;
    }
}
