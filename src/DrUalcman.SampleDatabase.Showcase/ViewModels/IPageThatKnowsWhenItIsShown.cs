namespace DrUalcman.SampleDatabase.Showcase.ViewModels;

public interface IPageThatKnowsWhenItIsShown
{
    Task PageShownAsync();

    Task PageLeftAsync();
}
