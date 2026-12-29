namespace DrUalcman.SampleDatabase.Showcase.Events;

public sealed record OrderJourneyOutcome(long OrderNumber, bool Reserved, bool Shipped, bool ShippedInStoreWithItsSurvey);
