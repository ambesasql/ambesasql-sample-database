namespace DrUalcman.SampleDatabase.Showcase.Tests;

public sealed class FactWithServersAttribute : FactAttribute
{
    public FactWithServersAttribute(bool needsTheServerOfHeadquarters = false)
    {
        List<string> variables = [PleamarCopyFiles.LICENSE_VARIABLE, TestServer.STORE_SERVER_VARIABLE, TestServer.STORE_SERVER_PASSWORD_VARIABLE];
        if (needsTheServerOfHeadquarters)
        {
            variables.Add(TestServer.HEADQUARTERS_SERVER_VARIABLE);
            variables.Add(TestServer.HEADQUARTERS_SERVER_PASSWORD_VARIABLE);
        }
        List<string> missingVariables = variables.Where(variable => string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(variable))).ToList();
        if (missingVariables.Count > 0)
        {
            Skip = $"Set {string.Join(", ", missingVariables)}: the license of Pleamar, and the address (host:port) and the password of dominus of " +
                "each AmbesaSQL® Server of the tests, Pleamar too; the second one with the ServerName headquarters.";
        }
    }
}
