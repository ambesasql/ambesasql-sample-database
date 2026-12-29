using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Licensing;
using DrUalcman.SampleDatabase.Showcase.Recognition;
using DrUalcman.SampleDatabase.Showcase.ViewModels;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

[Collection(MareaCopyCollection.NAME)]
public sealed class MareaCopyRecognitionTests(MareaCopyFiles copy)
{
    [FactWithLicense(MareaCopyFiles.LICENSE_VARIABLE)]
    public async Task The_copy_of_Marea_with_its_license_is_recognized_by_the_events_of_Store_and_everything_runs()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start(copy.LicenseFile);
        await program.RestoreAsync(copy.Files);

        ThisCopyPageViewModel thisCopy = await program.OpenThisCopyPageAsync();

        Assert.Equal(SampleCopyEdition.Marea, thisCopy.RecognizedCopy.Edition);
        Assert.Contains("OrderPlaced", thisCopy.RecognizedCopy.HowItWasRecognized);
        Assert.Empty(thisCopy.LockedParts);
        Assert.Contains(ThisCopyPageViewModel.EVERYTHING_RUNS_TEXT, thisCopy.EditionsText);
        Assert.StartsWith("41 tables, 2 event queues, ", thisCopy.Databases[0].TablesAndSize);
        Assert.StartsWith("10 tables, 2 event queues, ", thisCopy.Databases[1].TablesAndSize);
    }

    [FactWithLicense(MareaCopyFiles.LICENSE_VARIABLE)]
    public async Task Store_of_Marea_with_Community_is_Marea_and_shows_what_does_not_run_with_the_edition_that_unlocks_it()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start();
        await program.RestoreAsync(copy.Files);
        Assert.False(program.StatementsThatRan[1].Succeeded);

        ThisCopyPageViewModel thisCopy = await program.OpenThisCopyPageAsync();

        Assert.Equal(SampleCopyEdition.Marea, thisCopy.RecognizedCopy.Edition);
        Assert.StartsWith("This copy is of AmbesaSQL® Marea. The engine runs AmbesaSQL® Community.", thisCopy.EditionsText);
        Assert.False(thisCopy.HasMissingWarehouse);
        Assert.Equal([SampleCopyEdition.Remanso, SampleCopyEdition.Marea], thisCopy.LockedPartsGroups.Select(group => group.UnlockedBy));
        Assert.Contains("The job MonthlyClosing of Store (NOT LICENSED in INFORMATION_SCHEMA.JOBS).", thisCopy.LockedPartsGroups[0].WhatDoesNotRun);
        LockedPartsGroup marea = thisCopy.LockedPartsGroups[1];
        Assert.Equal("Warehouse is not restored: AmbesaSQL® Community keeps 1 database, and this copy has two.", marea.WhatDoesNotRun[0]);
        Assert.Contains("The event OrderPlaced that Store sends (NOT LICENSED in INFORMATION_SCHEMA.EVENTS).", marea.WhatDoesNotRun);
        Assert.Contains(marea.WhatDoesNotRun, part => part.StartsWith("The event link MarkShipped of Store", StringComparison.Ordinal));
        Assert.Contains(marea.WhatDoesNotRun, part => part.StartsWith("The row expiry ", StringComparison.Ordinal));
        Assert.Equal(EditionTrialLink.TRIAL_PAGE + "marea", marea.TrialLink);
    }
}
