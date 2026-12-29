using DrUalcman.SampleDatabase.Generator.Data.Reference;

namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>What the generators share while they make the data: the random values, the lists, the volumes, the tables and the rows that later tables point to.</summary>
public sealed class SampleGenerationContext(SampleRandom random, ReferenceDataCatalog reference, ScaleVolumes volumes)
{
    public SampleRandom Random { get; } = random;

    public ReferenceDataCatalog Reference { get; } = reference;

    public ScaleVolumes Volumes { get; } = volumes;

    public GeneratedDataSet DataSet { get; } = new GeneratedDataSet();

    public List<PlacedCity> Cities { get; } = new List<PlacedCity>();

    public List<GeneratedClub> Clubs { get; } = new List<GeneratedClub>();

    public List<GeneratedPerson> Customers { get; } = new List<GeneratedPerson>();

    public List<GeneratedCustomer> CustomerProfiles { get; } = new List<GeneratedCustomer>();

    public List<GeneratedShop> Shops { get; } = new List<GeneratedShop>();

    public List<GeneratedPerson> Employees { get; } = new List<GeneratedPerson>();

    public List<GeneratedStaffMember> StaffMembers { get; } = new List<GeneratedStaffMember>();

    public List<int> CustomerServiceEmployeeIds { get; } = new List<int>();

    public List<GeneratedAccount> Accounts { get; } = new List<GeneratedAccount>();

    public List<GeneratedProduct> Products { get; } = new List<GeneratedProduct>();

    public List<GeneratedVariant> Variants { get; } = new List<GeneratedVariant>();

    public List<GeneratedPromotion> Promotions { get; } = new List<GeneratedPromotion>();

    public List<GeneratedDeliveryZone> DeliveryZones { get; } = new List<GeneratedDeliveryZone>();

    public List<GeneratedOrder> Orders { get; } = new List<GeneratedOrder>();

    public List<GeneratedWarehouse> Warehouses { get; } = new List<GeneratedWarehouse>();

    public List<GeneratedEntry> TournamentEntries { get; } = new List<GeneratedEntry>();

    public HashSet<string> UsedEmails { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    public AddressBook Addresses { get; set; } = null!;

    public PlacedCity CityNamed(string cityName) => Cities.Single(placedCity => placedCity.City.Name == cityName);

    /// <summary>
    /// The city of a customer or a club: seven out of ten in Spain, where the company is, and the big cities (first in the list) more often
    /// than the small ones.
    /// </summary>
    public PlacedCity PickCityOfSomebody()
    {
        List<PlacedCity> candidateCities = Random.Chance(0.7)
            ? Cities.Where(placedCity => placedCity.City.CountryCode == "ES").ToList()
            : Cities.Where(placedCity => placedCity.City.CountryCode != "ES").ToList();
        double biasedFraction = Random.Fraction() * Random.Fraction();
        PlacedCity chosenCity = candidateCities[(int)(biasedFraction * candidateCities.Count)];
        return chosenCity;
    }
}
