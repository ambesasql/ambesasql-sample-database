namespace DrUalcman.SampleDatabase.Showcase.Activity;

public sealed record WhatJustHappened(string Title, string Explanation, IReadOnlyList<ReadAndItsRows> Reads, string EventData = "")
{
    public bool HasEventData => EventData.Length > 0;
}
