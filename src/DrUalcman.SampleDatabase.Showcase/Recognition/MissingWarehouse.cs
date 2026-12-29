using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Licensing;

namespace DrUalcman.SampleDatabase.Showcase.Recognition;

public static class MissingWarehouse
{
    public const int DATABASES_OF_A_PAID_COPY = 2;

    public static bool IsMissing(RecognizedCopy copy, CopyCatalog catalog)
    {
        bool isMissing = copy.IsSampleCopy && copy.Edition >= SampleCopyEdition.Remanso && catalog.Database(SampleDatabaseNames.WAREHOUSE) is null;
        return isMissing;
    }

    public static bool LicenseKeepsItOut(RunningLicense license)
    {
        bool keepsItOut = license.MaxDatabases is not null && license.MaxDatabases < DATABASES_OF_A_PAID_COPY;
        return keepsItOut;
    }

    public static string? RestoreAgainExplanation(RecognizedCopy copy, CopyCatalog catalog, RunningLicense license)
    {
        string? explanation = IsMissing(copy, catalog) && !LicenseKeepsItOut(license)
            ? "Warehouse is not restored: restore the copy again with its two files, Store and Warehouse."
            : null;
        return explanation;
    }
}
