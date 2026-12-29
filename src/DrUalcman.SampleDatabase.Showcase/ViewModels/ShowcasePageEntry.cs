using CommunityToolkit.Mvvm.ComponentModel;
using DrUalcman.SampleDatabase.Showcase.Copies;

namespace DrUalcman.SampleDatabase.Showcase.ViewModels;

public sealed record ShowcasePageEntry(string Title, ObservableObject Page, SampleCopyEdition? ShownFromEdition, bool OnlyOnAServer = false)
{
    public bool IsShownFor(SampleCopyEdition? editionOfTheCopy, bool isOnAServer = false)
    {
        bool isShownForTheEdition = ShownFromEdition is null || (editionOfTheCopy is not null && ShownFromEdition <= editionOfTheCopy);
        bool isShown = isShownForTheEdition && (!OnlyOnAServer || isOnAServer);
        return isShown;
    }
}
