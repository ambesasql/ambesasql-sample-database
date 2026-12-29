using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Recognition;
using DrUalcman.SampleDatabase.Showcase.ViewModels;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

public sealed class RemansoCopyRecognitionTests(RemansoCopyFiles copy) : IClassFixture<RemansoCopyFiles>
{
    [FactWithLicense(RemansoCopyFiles.LICENSE_VARIABLE)]
    public async Task The_copy_of_Remanso_is_recognized_by_the_jobs_of_Store_and_shows_where_its_backups_go()
    {
        await using ProgramUnderTest program = ProgramUnderTest.Start(copy.LicenseFile);
        await program.RestoreAsync(copy.FilesForThisProgram);

        ThisCopyPageViewModel thisCopy = await program.OpenThisCopyPageAsync();

        Assert.Equal(SampleCopyEdition.Remanso, thisCopy.RecognizedCopy.Edition);
        Assert.Empty(thisCopy.LockedParts);
        Assert.False(thisCopy.HasMissingWarehouse);
        Assert.Equal([SampleDatabaseNames.STORE, SampleDatabaseNames.WAREHOUSE], thisCopy.Databases.Select(database => database.Name));
        Assert.True(thisCopy.HasAutomation);
        Assert.Contains("only run while it is open", thisCopy.AutomationText);
        Assert.Contains(CopyAutomation.BACKUP_FOLDER, thisCopy.BackupsText);
        Assert.Equal(string.Join(Environment.NewLine, "USE Store;", "DROP JOB NightlyBackup;", "DROP JOB SundayFullBackup;",
            "USE Warehouse;", "DROP JOB NightlyBackup;", "DROP JOB SundayFullBackup;"), thisCopy.DropBackupJobsSql);
        Assert.Equal("Remanso (this copy)", Assert.Single(thisCopy.WorkRows[0].Cells, cell => cell.IsThisEdition).Text);
    }
}
