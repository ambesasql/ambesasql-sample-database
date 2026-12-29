using DrUalcman.SampleDatabase.Generator.Schema;

namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>The judo clubs, invented: a Japanese word and their city make the name, never a real club.</summary>
public static class ClubsGenerator
{
    public static void Generate(SampleGenerationContext context)
    {
        SampleRandom random = context.Random;
        GeneratedTable clubsTable = context.DataSet.AddTable("Clubs", SchemaPart.Store,
            "Id", "Name", "City", "Address", "Location", "DojoAreaSquareMeters", "FoundedOn");
        HashSet<string> usedClubNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (clubsTable.Rows.Count < context.Volumes.Clubs)
        {
            PlacedCity placedCity = context.PickCityOfSomebody();
            string clubName = "Judo Club " + random.Pick(context.Reference.ClubWords) + " " + placedCity.City.Name;
            if (usedClubNames.Add(clubName))
            {
                int clubId = clubsTable.NextId;
                GeneratedAddress address = context.Addresses.Add(placedCity);
                clubsTable.AddRow(
                    SqlLiteral.Integer(clubId),
                    SqlLiteral.Text(clubName),
                    SqlLiteral.Integer(placedCity.Id),
                    SqlLiteral.Integer(address.Id),
                    SqlLiteral.Point(address.Longitude, address.Latitude),
                    SqlLiteral.Number(random.Between(160, 1200) / 2m),
                    SqlLiteral.Date(random.DateBetween(new DateOnly(1965, 1, 1), new DateOnly(2022, 12, 31))));
                context.Clubs.Add(new GeneratedClub(clubId, placedCity));
            }
        }
    }
}
