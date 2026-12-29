using DrUalcman.SampleDatabase.Generator.Options;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

public sealed class PleamarCopyFiles() : PaidCopyFiles(SampleEdition.Pleamar, LICENSE_VARIABLE)
{
    public const string LICENSE_VARIABLE = "DRUALCMAN_PLEAMAR_LICENSE";
}
