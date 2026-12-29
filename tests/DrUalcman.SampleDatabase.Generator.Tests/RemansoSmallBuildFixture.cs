using DrUalcman.SampleDatabase.Generator.Options;

namespace DrUalcman.SampleDatabase.Generator.Tests;

public sealed class RemansoSmallBuildFixture() : LicensedSmallBuildFixture(SampleEdition.Remanso, LICENSE_VARIABLE)
{
    public const string LICENSE_VARIABLE = "DRUALCMAN_REMANSO_LICENSE";
}
