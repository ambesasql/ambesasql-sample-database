namespace DrUalcman.SampleDatabase.Generator.Data.Reference;

/// <summary>A country where the company sells: its VAT, its telephone prefix and how its streets and postal codes are written ('#' a digit, '?' a letter).</summary>
public sealed record ReferenceCountry(string Code, string Name, decimal VatPercent, string CallingCode, string StreetPattern, string PostalCodePattern);
