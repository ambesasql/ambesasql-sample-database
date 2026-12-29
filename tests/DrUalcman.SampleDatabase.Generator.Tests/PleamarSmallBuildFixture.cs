using DrUalcman.SampleDatabase.Generator.Options;

namespace DrUalcman.SampleDatabase.Generator.Tests;

public sealed class PleamarSmallBuildFixture() : LicensedSmallBuildFixture(SampleEdition.Pleamar, LICENSE_VARIABLE)
{
    public const string LICENSE_VARIABLE = "DRUALCMAN_PLEAMAR_LICENSE";
}
