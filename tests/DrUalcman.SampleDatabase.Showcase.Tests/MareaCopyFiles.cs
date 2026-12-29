using DrUalcman.SampleDatabase.Generator.Options;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

public sealed class MareaCopyFiles() : PaidCopyFiles(SampleEdition.Marea, LICENSE_VARIABLE)
{
    public const string LICENSE_VARIABLE = "DRUALCMAN_MAREA_LICENSE";
}
