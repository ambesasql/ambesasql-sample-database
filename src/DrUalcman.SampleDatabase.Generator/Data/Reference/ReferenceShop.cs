namespace DrUalcman.SampleDatabase.Generator.Data.Reference;

/// <summary>A shop of the company: its city, the district that names it when the city has more than one, and its opening hours.</summary>
public sealed record ReferenceShop(string CityName, string? District, TimeOnly OpensAt, TimeOnly ClosesAt, IReadOnlyList<string> OpeningDays);
