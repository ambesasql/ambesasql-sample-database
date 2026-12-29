namespace DrUalcman.SampleDatabase.Showcase.Tests;

public sealed class FactWithLicenseAttribute : FactAttribute
{
    public FactWithLicenseAttribute(params string[] licenseVariables)
    {
        List<string> missingVariables = licenseVariables.Where(variable => string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(variable))).ToList();
        if (missingVariables.Count > 0)
        {
            Skip = $"Set {string.Join(" and ", missingVariables)} to the .ambesalic file of the edition to run it.";
        }
    }
}
