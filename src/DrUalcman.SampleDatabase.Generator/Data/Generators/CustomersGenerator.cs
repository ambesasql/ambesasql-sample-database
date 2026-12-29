using DrUalcman.SampleDatabase.Generator.Data.Reference;
using DrUalcman.SampleDatabase.Generator.Schema;

namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>
/// The customers: judokas of every age, parents and coaches, two out of three members of a club (and living in its city), each with the
/// address they own, their preferences as JSON and their tags as a list.
/// </summary>
public static class CustomersGenerator
{
    private static readonly string[] CustomerEmailDomains = ["example.com", "example.org", "example.net"];

    public static void Generate(SampleGenerationContext context)
    {
        SampleRandom random = context.Random;
        GeneratedTable customersTable = context.DataSet.AddTable("Customers", SchemaPart.Store,
            "Id", "FirstName", "LastName", "Email", "Phone", "BirthDate", "Gender", "Belt", "Dan", "WeightKg", "Club", "Address", "Preferences", "Tags",
            "CreatedAt");
        for (int customerNumber = 0; customerNumber < context.Volumes.Customers; customerNumber++)
        {
            int customerId = customersTable.NextId;
            string gender = random.Chance(0.45) ? "F" : "M";
            string firstName = random.Pick(gender == "F" ? context.Reference.FemaleFirstNames : context.Reference.MaleFirstNames);
            string lastName = random.Pick(context.Reference.LastNames);
            GeneratedClub? club = random.Chance(0.65) ? random.Pick(context.Clubs) : null;
            PlacedCity placedCity = club?.City ?? context.PickCityOfSomebody();
            ReferenceCountry country = context.Reference.Country(placedCity.City.CountryCode);
            int age = AgeOfACustomer(random);
            DateOnly birthDate = SampleCalendar.LastDay.AddYears(-age).AddDays(-random.Between(0, 364));
            JudokaProfile profile = JudokaProfile.For(age, gender, random);
            string email = EmailAddresses.Make(firstName, lastName, random.Pick(CustomerEmailDomains), context.UsedEmails);
            GeneratedAddress address = context.Addresses.Add(placedCity);
            List<string> tags = TagsOf(age, profile, random);
            DateOnly createdOn = random.GrowingDateBetween(SampleCalendar.CompanyFoundedOn, SampleCalendar.LastDay);
            DateTimeOffset createdAt = SampleCalendar.InstantIn(placedCity.City.TimeZone, createdOn, random.TimeBetween(8, 22));
            customersTable.AddRow(
                SqlLiteral.Integer(customerId),
                SqlLiteral.Text(firstName),
                SqlLiteral.Text(lastName),
                SqlLiteral.Text(email),
                SqlLiteral.OptionalText(random.Chance(0.85) ? country.CallingCode + " " + random.Digits(9) : null),
                SqlLiteral.Date(birthDate),
                SqlLiteral.Text(gender),
                SqlLiteral.Text(profile.Belt),
                SqlLiteral.OptionalInteger(profile.Dan),
                SqlLiteral.Number(profile.WeightKg),
                SqlLiteral.OptionalInteger(club?.Id),
                SqlLiteral.Integer(address.Id),
                SqlLiteral.Json(PreferencesOf(country.Code, random)),
                tags.Count == 0 ? SqlLiteral.NULL : SqlLiteral.TextArray(tags),
                SqlLiteral.Timestamp(createdAt));
            context.Customers.Add(new GeneratedPerson(customerId, email, club?.Id));
            context.CustomerProfiles.Add(new GeneratedCustomer(customerId, club?.Id, createdAt, address, gender, birthDate, profile.WeightKg, profile.Belt));
        }
    }

    private static int AgeOfACustomer(SampleRandom random)
    {
        double ageGroup = random.Fraction();
        int age = ageGroup < 0.4 ? random.Between(6, 17) : ageGroup < 0.8 ? random.Between(18, 40) : random.Between(41, 70);
        return age;
    }

    private static List<string> TagsOf(int age, JudokaProfile profile, SampleRandom random)
    {
        List<string> tags = new List<string>();
        if (age < 18)
        {
            tags.Add("kids");
        }
        if ((profile.Belt == "brown" || profile.Belt == "black") && random.Chance(0.5))
        {
            tags.Add("competitor");
        }
        if (profile.Dan >= 2 && random.Chance(0.6))
        {
            tags.Add("coach");
        }
        if (age >= 30 && random.Chance(0.25))
        {
            tags.Add("parent");
        }
        if (age >= 35 && random.Chance(0.3))
        {
            tags.Add("veteran");
        }
        return tags;
    }

    private static string PreferencesOf(string countryCode, SampleRandom random)
    {
        string language = countryCode switch
        {
            "ES" => "es",
            "PT" => "pt",
            "FR" or "BE" or "LU" or "CH" => "fr",
            "IT" => "it",
            "DE" or "AT" => "de",
            _ => "en"
        };
        string newsletter = random.Chance(0.4) ? "true" : "false";
        string contactBy = random.Chance(0.7) ? "email" : "phone";
        string preferences = $$"""{"newsletter": {{newsletter}}, "language": "{{language}}", "contactBy": "{{contactBy}}"}""";
        return preferences;
    }
}
