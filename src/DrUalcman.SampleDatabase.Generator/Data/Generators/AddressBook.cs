using DrUalcman.SampleDatabase.Generator.Data.Reference;
using DrUalcman.SampleDatabase.Generator.Schema;

namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>
/// The table Addresses, filled as the clubs, customers and shops need an address: a street written as its country writes them, a postal code
/// with its country's shape and a point a few kilometres from the centre of its city.
/// </summary>
public sealed class AddressBook(SampleGenerationContext context)
{
    private const double MAXIMUM_DEGREES_FROM_THE_CENTRE = 0.03;

    private readonly GeneratedTable AddressesTable =
        context.DataSet.AddTable("Addresses", SchemaPart.Store, "Id", "Street", "PostalCode", "City", "Location");

    public GeneratedAddress Add(PlacedCity placedCity)
    {
        SampleRandom random = context.Random;
        ReferenceCountry country = context.Reference.Country(placedCity.City.CountryCode);
        int addressId = AddressesTable.NextId;
        string street = string.Format(country.StreetPattern, random.Pick(context.Reference.StreetNames)) + ", " + random.Between(1, 180);
        double longitude = Math.Round(placedCity.City.Longitude + (random.Fraction() * 2 - 1) * MAXIMUM_DEGREES_FROM_THE_CENTRE, 6);
        double latitude = Math.Round(placedCity.City.Latitude + (random.Fraction() * 2 - 1) * MAXIMUM_DEGREES_FROM_THE_CENTRE, 6);
        AddressesTable.AddRow(
            SqlLiteral.Integer(addressId),
            SqlLiteral.Text(street),
            SqlLiteral.Text(PostalCodeOf(country.PostalCodePattern, random)),
            SqlLiteral.Integer(placedCity.Id),
            SqlLiteral.Point(longitude, latitude));
        GeneratedAddress generatedAddress = new GeneratedAddress(addressId, longitude, latitude, placedCity);
        return generatedAddress;
    }

    private static string PostalCodeOf(string postalCodePattern, SampleRandom random)
    {
        char[] postalCode = postalCodePattern.ToCharArray();
        for (int position = 0; position < postalCode.Length; position++)
        {
            if (postalCode[position] == '#')
            {
                postalCode[position] = random.Digits(1)[0];
            }
            else if (postalCode[position] == '?')
            {
                postalCode[position] = random.UpperCaseLetter();
            }
        }
        string postalCodeText = new string(postalCode);
        return postalCodeText;
    }
}
