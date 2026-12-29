using DrUalcman.SampleDatabase.Generator.Data.Reference;
using DrUalcman.SampleDatabase.Generator.Schema;

namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>The countries and the cities, the same in both scales. A country code is a TEXT key, which AmbesaSQL® keeps in lower case.</summary>
public static class PlacesGenerator
{
    public static void Generate(SampleGenerationContext context)
    {
        GeneratedTable countriesTable = context.DataSet.AddTable("Countries", SchemaPart.Store, "Code", "Name", "VatPercent");
        foreach (ReferenceCountry country in context.Reference.Countries)
        {
            countriesTable.AddRow(SqlLiteral.Text(country.Code.ToLowerInvariant()), SqlLiteral.Text(country.Name), SqlLiteral.Number(country.VatPercent));
        }
        GeneratedTable citiesTable = context.DataSet.AddTable("Cities", SchemaPart.Store, "Id", "Country", "Name", "Location", "TimeZone");
        foreach (ReferenceCity city in context.Reference.Cities)
        {
            int cityId = citiesTable.NextId;
            citiesTable.AddRow(SqlLiteral.Integer(cityId), SqlLiteral.Text(city.CountryCode.ToLowerInvariant()), SqlLiteral.Text(city.Name),
                SqlLiteral.Point(city.Longitude, city.Latitude), SqlLiteral.Text(city.TimeZone));
            context.Cities.Add(new PlacedCity(cityId, city));
        }
        context.Addresses = new AddressBook(context);
    }
}
