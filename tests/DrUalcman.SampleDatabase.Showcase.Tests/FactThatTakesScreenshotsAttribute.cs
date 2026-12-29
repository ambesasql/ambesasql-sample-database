namespace DrUalcman.SampleDatabase.Showcase.Tests;

public sealed class FactThatTakesScreenshotsAttribute : FactAttribute
{
    public const string SCREENSHOTS_FOLDER_VARIABLE = "DRUALCMAN_SCREENSHOTS_FOLDER";

    public FactThatTakesScreenshotsAttribute(bool needsTheTwoServers = false)
    {
        List<string> variables = [SCREENSHOTS_FOLDER_VARIABLE, PleamarCopyFiles.LICENSE_VARIABLE];
        if (needsTheTwoServers)
        {
            variables.Add(TestServer.STORE_SERVER_VARIABLE);
            variables.Add(TestServer.STORE_SERVER_PASSWORD_VARIABLE);
            variables.Add(TestServer.HEADQUARTERS_SERVER_VARIABLE);
            variables.Add(TestServer.HEADQUARTERS_SERVER_PASSWORD_VARIABLE);
        }
        List<string> missingVariables = variables.Where(variable => string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(variable))).ToList();
        if (missingVariables.Count > 0)
        {
            Skip = $"Set {string.Join(", ", missingVariables)} to take the screenshots of the site: the folder where they are written " +
                "(site/images/program), the license of Pleamar and, for Headquarters, the two AmbesaSQL® Server of the tests.";
        }
    }
}
