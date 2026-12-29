using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Licensing;

public static class MemoryEngineLicense
{
    public static async Task<StatementOutcome?> InstallTheLicenseSavedOnDiskAsync(OpenedEngine engine)
    {
        StatementOutcome? outcome = null;
        string? licenseFile = engine.KeepsDatabasesInMemory ? LicenseSavedOnDisk.FindNewestLicenseFile() : null;
        if (licenseFile is not null)
        {
            outcome = await LicenseInstallerWithSql.InstallAsync(engine.Databases, licenseFile);
        }
        return outcome;
    }
}
