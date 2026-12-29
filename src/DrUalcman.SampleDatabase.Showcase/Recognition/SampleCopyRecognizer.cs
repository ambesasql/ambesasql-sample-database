using DrUalcman.SampleDatabase.Showcase.Copies;

namespace DrUalcman.SampleDatabase.Showcase.Recognition;

public static class SampleCopyRecognizer
{
    public const string HEADQUARTERS_ALONE_EXPLANATION =
        "Only Headquarters is here: it is the third database of the copy of Pleamar, alone on a second AmbesaSQL® Server, and it only receives " +
        "what Store sends. Connect this program to the server of Store and Warehouse, and its screen «Headquarters» connects to this one.";

    public static IReadOnlyList<string> TablesOfTheModel { get; } = ["Orders", "Customers", "ProductVariants"];

    public static RecognizedCopy Recognize(CopyCatalog catalog)
    {
        DatabaseCatalog? store = catalog.Database(SampleDatabaseNames.STORE);
        DatabaseCatalog? communityDatabase = catalog.Database(SampleDatabaseNames.COMMUNITY_DATABASE);
        RecognizedCopy recognizedCopy;
        if (catalog.Databases.Count == 0)
        {
            recognizedCopy = new RecognizedCopy(CopyRecognitionState.NoCopyRestored, null, "Restore one in «Restore a copy».");
        }
        else if (store is not null)
        {
            recognizedCopy = RecognizeByStore(store);
        }
        else if (communityDatabase is not null)
        {
            recognizedCopy = RecognizeByCommunityDatabase(communityDatabase);
        }
        else if (catalog.Databases.All(database => database.Name == SampleDatabaseNames.HEADQUARTERS))
        {
            recognizedCopy = NotASampleCopy(HEADQUARTERS_ALONE_EXPLANATION);
        }
        else
        {
            string databaseNames = string.Join(" and ", catalog.Databases.Select(database => database.Name));
            recognizedCopy = NotASampleCopy($"Only {databaseNames} is restored: a copy is recognized by Store, or by DrUalcman in Community.");
        }
        return recognizedCopy;
    }

    private static RecognizedCopy RecognizeByStore(DatabaseCatalog store)
    {
        RecognizedCopy recognizedCopy;
        if (store.HasEncryptionKey && !store.CatalogIsReadable)
        {
            recognizedCopy = new RecognizedCopy(CopyRecognitionState.SampleCopy, SampleCopyEdition.Pleamar,
                "Store has an encryption key (ENCRYPTION_KEY in INFORMATION_SCHEMA.SCHEMATA), which only the copy of Pleamar has. Without AmbesaSQL® " +
                "Pleamar or Developer the engine does not use it, not even its catalog: only its name and its key are seen.");
        }
        else if (!store.CatalogIsReadable)
        {
            recognizedCopy = NotASampleCopy($"The catalog of Store cannot be read: {store.UnreadableCatalogMessage}");
        }
        else if (!HasTheTablesOfTheModel(store))
        {
            recognizedCopy = NotASampleCopy(MissingTablesExplanation(store));
        }
        else if (store.HasEncryptionKey)
        {
            recognizedCopy = new RecognizedCopy(CopyRecognitionState.SampleCopy, SampleCopyEdition.Pleamar,
                "Store has an encryption key (ENCRYPTION_KEY in INFORMATION_SCHEMA.SCHEMATA), which only the copy of Pleamar has.");
        }
        else if (store.Events.Count > 0)
        {
            recognizedCopy = new RecognizedCopy(CopyRecognitionState.SampleCopy, SampleCopyEdition.Marea,
                $"Store sends events ({string.Join(", ", store.Events.Select(storeEvent => storeEvent.Name))} in INFORMATION_SCHEMA.EVENTS), " +
                "which the copies from Marea have, and has no encryption key, which only Pleamar has.");
        }
        else if (store.Jobs.Any(job => job.IsUserJob))
        {
            recognizedCopy = new RecognizedCopy(CopyRecognitionState.SampleCopy, SampleCopyEdition.Remanso,
                $"Store has jobs ({string.Join(", ", store.Jobs.Where(job => job.IsUserJob).Select(job => job.Name))} in INFORMATION_SCHEMA.JOBS) " +
                "and no events: the work between the two databases is done by jobs, as in Remanso.");
        }
        else
        {
            recognizedCopy = NotASampleCopy("Store has the tables of the model, but neither the jobs of Remanso nor the events of Marea.");
        }
        return recognizedCopy;
    }

    private static RecognizedCopy RecognizeByCommunityDatabase(DatabaseCatalog communityDatabase)
    {
        RecognizedCopy recognizedCopy;
        if (!communityDatabase.CatalogIsReadable)
        {
            recognizedCopy = NotASampleCopy($"The catalog of DrUalcman cannot be read: {communityDatabase.UnreadableCatalogMessage}");
        }
        else if (!HasTheTablesOfTheModel(communityDatabase))
        {
            recognizedCopy = NotASampleCopy(MissingTablesExplanation(communityDatabase));
        }
        else
        {
            recognizedCopy = new RecognizedCopy(CopyRecognitionState.SampleCopy, SampleCopyEdition.Community,
                "DrUalcman, with the tables of the model, is the one database of the copy of Community.");
        }
        return recognizedCopy;
    }

    private static bool HasTheTablesOfTheModel(DatabaseCatalog database)
    {
        bool hasThem = TablesOfTheModel.All(database.HasTable);
        return hasThem;
    }

    private static string MissingTablesExplanation(DatabaseCatalog database)
    {
        string missingTables = string.Join(", ", TablesOfTheModel.Where(tableName => !database.HasTable(tableName)));
        string explanation = $"{database.Name} does not have the tables of the model ({missingTables} missing).";
        return explanation;
    }

    private static RecognizedCopy NotASampleCopy(string reason)
    {
        RecognizedCopy recognizedCopy = new RecognizedCopy(CopyRecognitionState.NotASampleCopy, null, reason);
        return recognizedCopy;
    }
}
