namespace DrUalcman.SampleDatabase.Showcase.Activity;

public sealed record SimulatorPace(string Label, TimeSpan Interval)
{
    public static IReadOnlyList<SimulatorPace> All { get; } =
    [
        new SimulatorPace("One every 5 seconds", TimeSpan.FromSeconds(5)),
        new SimulatorPace("One every 3 seconds", TimeSpan.FromSeconds(3)),
        new SimulatorPace("One every 2 seconds", TimeSpan.FromSeconds(2)),
        new SimulatorPace("One per second", TimeSpan.FromSeconds(1))
    ];

    public override string ToString()
    {
        return Label;
    }
}
