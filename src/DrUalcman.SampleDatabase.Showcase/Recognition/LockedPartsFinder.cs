using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Licensing;

namespace DrUalcman.SampleDatabase.Showcase.Recognition;

public static class LockedPartsFinder
{
    public static IReadOnlyList<LockedPart> Find(RecognizedCopy copy, CopyCatalog catalog, RunningLicense license)
    {
        List<LockedPart> lockedParts = [];
        if (copy.IsSampleCopy)
        {
            if (MissingWarehouse.IsMissing(copy, catalog) && MissingWarehouse.LicenseKeepsItOut(license))
            {
                lockedParts.Add(new LockedPart(
                    $"Warehouse is not restored: AmbesaSQL® {license.EditionName} keeps {license.MaxDatabases} database, and this copy has two.",
                    copy.Edition.GetValueOrDefault()));
            }
            foreach (DatabaseCatalog database in catalog.Databases)
            {
                lockedParts.AddRange(LockedPartsOf(database));
            }
        }
        return lockedParts;
    }

    private static IEnumerable<LockedPart> LockedPartsOf(DatabaseCatalog database)
    {
        List<LockedPart> lockedParts = [];
        if (database.HasEncryptionKey && !database.CatalogIsReadable)
        {
            lockedParts.Add(new LockedPart(
                $"{database.Name} has an encryption key, and a database with a key is not used: none of its tables, jobs or events.",
                SampleCopyEdition.Pleamar));
        }
        foreach (CatalogJob job in database.Jobs.Where(job => job.IsNotLicensed))
        {
            lockedParts.Add(job.IsUserJob
                ? new LockedPart($"The job {job.Name} of {database.Name} (NOT LICENSED in INFORMATION_SCHEMA.JOBS).", SampleCopyEdition.Remanso)
                : new LockedPart($"The row expiry {job.Name} of {database.Name} (NOT LICENSED in INFORMATION_SCHEMA.JOBS).", SampleCopyEdition.Marea));
        }
        foreach (CatalogEvent databaseEvent in database.Events.Where(databaseEvent => databaseEvent.IsNotLicensed))
        {
            lockedParts.Add(new LockedPart($"The event {databaseEvent.Name} that {database.Name} sends (NOT LICENSED in INFORMATION_SCHEMA.EVENTS).",
                SampleCopyEdition.Marea));
        }
        foreach (CatalogEventLink eventLink in database.EventLinks.Where(eventLink => eventLink.IsNotLicensed))
        {
            lockedParts.Add(new LockedPart($"The event link {eventLink.Name} of {database.Name} (NOT LICENSED in INFORMATION_SCHEMA.EVENT_LINKS).",
                eventLink.ComesFromAnotherServer ? SampleCopyEdition.Pleamar : SampleCopyEdition.Marea));
        }
        return lockedParts;
    }
}
