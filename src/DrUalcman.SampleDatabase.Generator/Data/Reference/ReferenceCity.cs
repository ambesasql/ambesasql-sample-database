namespace DrUalcman.SampleDatabase.Generator.Data.Reference;

/// <summary>A real city, with its real coordinates and time zone.</summary>
public sealed record ReferenceCity(string CountryCode, string Name, double Longitude, double Latitude, string TimeZone);
