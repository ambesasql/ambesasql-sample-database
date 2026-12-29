using DrUalcman.SampleDatabase.Generator.Options;

namespace DrUalcman.SampleDatabase.Generator.Tests;

public sealed class MareaSmallBuildFixture() : LicensedSmallBuildFixture(SampleEdition.Marea, LICENSE_VARIABLE)
{
    public const string LICENSE_VARIABLE = "DRUALCMAN_MAREA_LICENSE";
}
