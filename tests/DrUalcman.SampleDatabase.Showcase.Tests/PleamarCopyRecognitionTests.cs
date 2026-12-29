using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Recognition;
using DrUalcman.SampleDatabase.Showcase.ViewModels;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

[Collection(PleamarCopyCollection.NAME)]
public sealed class PleamarCopyRecognitionTests(PleamarCopyFiles copy)
{
    [FactWithLicense(PleamarCopyFiles.LICENSE_VARIABLE)]
    public async Task The_copy_of_Pleamar_is_recognized_by_the_key_of_Store_and_its_encrypted_tables_wait_for_the_password()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start(copy.LicenseFile);
        await program.RestoreAsync(copy.FilesForThisProgram);

        ThisCopyPageViewModel thisCopy = await program.OpenThisCopyPageAsync();

        Assert.Equal(SampleCopyEdition.Pleamar, thisCopy.RecognizedCopy.Edition);
        Assert.Empty(thisCopy.LockedParts);
        Assert.Equal("4 encrypted tables: their rows are counted once the password of Store is given.", thisCopy.Databases[0].Note);
        Assert.StartsWith("45 tables, 2 event queues, ", thisCopy.Databases[0].TablesAndSize);
    }

    [FactWithLicense(PleamarCopyFiles.LICENSE_VARIABLE, MareaCopyFiles.LICENSE_VARIABLE)]
    public async Task Store_of_Pleamar_with_Marea_is_Pleamar_by_its_name_and_key_and_its_catalog_is_not_read()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start(Environment.GetEnvironmentVariable(MareaCopyFiles.LICENSE_VARIABLE));
        await program.RestoreAsync(copy.FilesForThisProgram);

        ThisCopyPageViewModel thisCopy = await program.OpenThisCopyPageAsync();

        Assert.Equal(SampleCopyEdition.Pleamar, thisCopy.RecognizedCopy.Edition);
        Assert.Contains("only its name and its key are seen", thisCopy.RecognizedCopy.HowItWasRecognized);
        CopyDatabaseSummary store = thisCopy.Databases[0];
        Assert.Equal("Its catalog is not read", store.TablesAndSize);
        Assert.True(store.HasNote);
        LockedPart lockedStore = Assert.Single(thisCopy.LockedParts, part => part.UnlockedBy == SampleCopyEdition.Pleamar);
        Assert.StartsWith("Store has an encryption key", lockedStore.WhatDoesNotRun);
    }
}
