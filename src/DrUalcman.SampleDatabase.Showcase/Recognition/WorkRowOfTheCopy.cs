using DrUalcman.SampleDatabase.Showcase.Copies;

namespace DrUalcman.SampleDatabase.Showcase.Recognition;

public sealed record WorkRowOfTheCopy(string Work, IReadOnlyList<WorkCell> Cells)
{
    public static WorkRowOfTheCopy Header(SampleCopyEdition? editionOfTheCopy)
    {
        WorkRowOfTheCopy header = new WorkRowOfTheCopy("Work", Enum.GetValues<SampleCopyEdition>()
            .Select(edition => new WorkCell(edition == editionOfTheCopy ? $"{edition} (this copy)" : edition.ToString(), edition == editionOfTheCopy))
            .ToList());
        return header;
    }

    public static WorkRowOfTheCopy Of(WorkBetweenDatabasesRow row, SampleCopyEdition? editionOfTheCopy)
    {
        WorkRowOfTheCopy rowOfTheCopy = new WorkRowOfTheCopy(row.Work,
        [
            new WorkCell(row.Community, editionOfTheCopy == SampleCopyEdition.Community),
            new WorkCell(row.Remanso, editionOfTheCopy == SampleCopyEdition.Remanso),
            new WorkCell(row.Marea, editionOfTheCopy == SampleCopyEdition.Marea),
            new WorkCell(row.Pleamar, editionOfTheCopy == SampleCopyEdition.Pleamar)
        ]);
        return rowOfTheCopy;
    }
}
