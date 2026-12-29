namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>A delivery zone, a rectangle on the map, with what a delivery to it costs and takes.</summary>
public sealed record GeneratedDeliveryZone(int Id, string CountryCode, double WestLongitude, double SouthLatitude, double EastLongitude,
    double NorthLatitude, decimal ShippingCost, int DeliveryDays)
{
    public bool Contains(double longitude, double latitude) =>
        longitude >= WestLongitude && longitude <= EastLongitude && latitude >= SouthLatitude && latitude <= NorthLatitude;
}