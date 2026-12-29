using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Licensing;

namespace DrUalcman.SampleDatabase.Showcase.Recognition;

public sealed record LockedPartsGroup(SampleCopyEdition UnlockedBy, IReadOnlyList<string> WhatDoesNotRun)
{
    public string Title => $"Unlocked by AmbesaSQL® {UnlockedBy}";

    public string TrialLink => EditionTrialLink.For(UnlockedBy);

    public string TrialText => $"Try AmbesaSQL® {UnlockedBy}";

    public static IReadOnlyList<LockedPartsGroup> GroupByEdition(IEnumerable<LockedPart> lockedParts)
    {
        List<LockedPartsGroup> groups = lockedParts.GroupBy(part => part.UnlockedBy).OrderBy(group => group.Key)
            .Select(group => new LockedPartsGroup(group.Key, group.Select(part => part.WhatDoesNotRun).ToList())).ToList();
        return groups;
    }
}
