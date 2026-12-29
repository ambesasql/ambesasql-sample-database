namespace DrUalcman.SampleDatabase.Generator.Tests;

/// <summary>A test of a paid edition, which runs only when the variable names the license file of that edition.</summary>
public sealed class FactWithLicenseAttribute : FactAttribute
{
    public FactWithLicenseAttribute(string licenseVariable)
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(licenseVariable)))
        {
            Skip = $"Set {licenseVariable} to the .ambesalic file of the edition to run it.";
        }
    }
}
