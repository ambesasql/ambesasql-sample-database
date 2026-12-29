using DrUalcman.SampleDatabase.Generator.Data.Reference;
using DrUalcman.SampleDatabase.Generator.Schema;

namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>
/// Two delivery zones for each country, the same in both scales: the area of its first city, cheaper and quicker, and the rest of the country,
/// a rectangle around all its cities. A delivery goes to the first zone that contains the address.
/// </summary>
public static class DeliveryZonesGenerator
{
    private const double CITY_AREA_HALF_SIDE_DEGREES = 0.35;
    private const double COUNTRY_MARGIN_DEGREES = 0.6;

    public static void Generate(SampleGenerationContext context)
    {
        GeneratedTable zonesTable = context.DataSet.AddTable("DeliveryZones", SchemaPart.Store, "Id", "Name", "Area", "ShippingCost", "DeliveryDays");
        foreach (ReferenceCountry country in context.Reference.Countries)
        {
            List<ReferenceCity> countryCities = context.Reference.Cities.Where(city => city.CountryCode == country.Code).ToList();
            ReferenceCity firstCity = countryCities[0];
            bool isSpain = country.Code == "ES";
            bool isNear = isSpain || country.Code == "PT" || country.Code == "FR" || country.Code == "AD";
            AddZone(context, zonesTable, country, country.Name + " - " + firstCity.Name + " area",
                firstCity.Longitude - CITY_AREA_HALF_SIDE_DEGREES, firstCity.Latitude - CITY_AREA_HALF_SIDE_DEGREES,
                firstCity.Longitude + CITY_AREA_HALF_SIDE_DEGREES, firstCity.Latitude + CITY_AREA_HALF_SIDE_DEGREES,
                isSpain ? 3.95m : isNear ? 7.95m : 11.95m, isSpain ? 1 : isNear ? 3 : 4);
            AddZone(context, zonesTable, country, country.Name + " - rest of the country",
                countryCities.Min(city => city.Longitude) - COUNTRY_MARGIN_DEGREES, countryCities.Min(city => city.Latitude) - COUNTRY_MARGIN_DEGREES,
                countryCities.Max(city => city.Longitude) + COUNTRY_MARGIN_DEGREES, countryCities.Max(city => city.Latitude) + COUNTRY_MARGIN_DEGREES,
                isSpain ? 4.95m : isNear ? 9.95m : 14.95m, isSpain ? 2 : isNear ? 4 : 6);
        }
    }

    /// <summary>The zone an address is delivered to: the area of the first city of its country if it is inside, or else the rest of the country.</summary>
    public static GeneratedDeliveryZone ZoneOf(SampleGenerationContext context, GeneratedAddress address)
    {
        List<GeneratedDeliveryZone> countryZones = context.DeliveryZones.Where(zone => zone.CountryCode == address.City.City.CountryCode).ToList();
        GeneratedDeliveryZone zone = countryZones.FirstOrDefault(candidate => candidate.Contains(address.Longitude, address.Latitude)) ?? countryZones[^1];
        return zone;
    }

    private static void AddZone(SampleGenerationContext context, GeneratedTable zonesTable, ReferenceCountry country, string name, double westLongitude,
        double southLatitude, double eastLongitude, double northLatitude, decimal shippingCost, int deliveryDays)
    {
        int zoneId = zonesTable.NextId;
        zonesTable.AddRow(SqlLiteral.Integer(zoneId), SqlLiteral.Text(name),
            SqlLiteral.Rectangle(westLongitude, southLatitude, eastLongitude, northLatitude),
            SqlLiteral.Number(shippingCost), SqlLiteral.Integer(deliveryDays));
        context.DeliveryZones.Add(new GeneratedDeliveryZone(zoneId, country.Code, westLongitude, southLatitude, eastLongitude, northLatitude,
            shippingCost, deliveryDays));
    }
}
