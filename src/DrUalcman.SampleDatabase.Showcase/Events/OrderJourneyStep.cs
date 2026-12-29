using DrUalcman.SampleDatabase.Showcase.Activity;

namespace DrUalcman.SampleDatabase.Showcase.Events;

public sealed record OrderJourneyStep(string Title, DateTimeOffset At, string Explanation, ReadAndItsRows Read)
{
    public string AtText => At.ToLocalTime().ToString("HH:mm:ss.fff");
}
