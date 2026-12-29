using DrUalcman.SampleDatabase.Showcase.Dialogs;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

public sealed class FakeConfirmationAsker : IConfirmationAsker
{
    public bool Answer { get; set; } = true;

    public List<string> QuestionsAsked { get; } = [];

    public Task<bool> ConfirmAsync(string question, string whatHappens, string confirmButtonText)
    {
        QuestionsAsked.Add(question);
        return Task.FromResult(Answer);
    }
}
