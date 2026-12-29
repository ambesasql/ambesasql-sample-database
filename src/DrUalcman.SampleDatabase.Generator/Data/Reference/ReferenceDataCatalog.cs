using System.Globalization;

namespace DrUalcman.SampleDatabase.Generator.Data.Reference;

/// <summary>
/// The lists the data is made from, written for the generator (no library of fake data: their licenses are not ours): the countries, the
/// real cities with their coordinates and time zones, the shops, and the names of people, streets and clubs.
/// </summary>
public sealed class ReferenceDataCatalog
{
    public required IReadOnlyList<ReferenceCountry> Countries { get; init; }

    public required IReadOnlyList<ReferenceCity> Cities { get; init; }

    public required IReadOnlyList<ReferenceShop> Shops { get; init; }

    public required IReadOnlyList<string> FemaleFirstNames { get; init; }

    public required IReadOnlyList<string> MaleFirstNames { get; init; }

    public required IReadOnlyList<string> LastNames { get; init; }

    public required IReadOnlyList<string> StreetNames { get; init; }

    public required IReadOnlyList<string> ClubWords { get; init; }

    public ReferenceCountry Country(string countryCode) => Countries.Single(country => country.Code == countryCode);

    public static ReferenceDataCatalog Load()
    {
        ReferenceDataCatalog catalog = new ReferenceDataCatalog
        {
            Countries = EmbeddedResourceReader.ReadRows("countries.csv")
                .Select(fields => new ReferenceCountry(fields[0], fields[1], decimal.Parse(fields[2], CultureInfo.InvariantCulture), fields[3], fields[4], fields[5]))
                .ToList(),
            Cities = EmbeddedResourceReader.ReadRows("cities.csv")
                .Select(fields => new ReferenceCity(fields[0], fields[1], double.Parse(fields[2], CultureInfo.InvariantCulture),
                    double.Parse(fields[3], CultureInfo.InvariantCulture), fields[4]))
                .ToList(),
            Shops = EmbeddedResourceReader.ReadRows("shops.csv")
                .Select(fields => new ReferenceShop(fields[0], fields[1].Length == 0 ? null : fields[1], TimeOnly.Parse(fields[2], CultureInfo.InvariantCulture),
                    TimeOnly.Parse(fields[3], CultureInfo.InvariantCulture), fields[4].Split(',')))
                .ToList(),
            FemaleFirstNames = EmbeddedResourceReader.ReadLines("female-first-names.txt"),
            MaleFirstNames = EmbeddedResourceReader.ReadLines("male-first-names.txt"),
            LastNames = EmbeddedResourceReader.ReadLines("last-names.txt"),
            StreetNames = EmbeddedResourceReader.ReadLines("street-names.txt"),
            ClubWords = EmbeddedResourceReader.ReadLines("club-words.txt")
        };
        return catalog;
    }
}
