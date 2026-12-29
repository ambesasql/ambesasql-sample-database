using System.Globalization;
using DrUalcman.SampleDatabase.Generator.Schema;

namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>
/// The tournaments from January 2024 to the first months of 2027: the halls, the 70 weight categories, the tournaments with their categories,
/// the athletes entered in each one in the category of their gender, age and weight on its day, the bouts of each category until its final,
/// the referees and the sponsorships. The tournaments still to come have reservations instead of entries.
/// </summary>
public static class TournamentsGenerator
{
    private static readonly string[] AgeGroups = ["U15", "U18", "U21", "Senior", "Veteran"];

    private static readonly Dictionary<string, decimal[]> UpperLimitsByAgeGroupAndGender = new Dictionary<string, decimal[]>
    {
        ["U15-M"] = [38, 42, 46, 50, 55, 60], ["U15-F"] = [36, 40, 44, 48, 52, 57],
        ["U18-M"] = [50, 55, 60, 66, 73, 81], ["U18-F"] = [44, 48, 52, 57, 63, 70],
        ["ADULT-M"] = [60, 66, 73, 81, 90, 100], ["ADULT-F"] = [48, 52, 57, 63, 70, 78]
    };

    private static readonly string[] Tiers = ["club", "regional", "national", "international"];
    private static readonly double[] TierWeights = [0.3, 0.35, 0.25, 0.1];
    private static readonly string[] Grades = ["regional", "national", "continental", "international"];
    private static readonly double[] GradeWeights = [0.45, 0.35, 0.15, 0.05];
    private static readonly string[] Scores = ["ippon", "waza-ari", "hansoku-make", "decision"];
    private static readonly double[] ScoreWeights = [0.55, 0.37, 0.05, 0.03];

    public static void Generate(SampleGenerationContext context)
    {
        List<GeneratedVenue> venues = GenerateVenues(context);
        List<WeightCategoryDefinition> weightCategories = GenerateWeightCategories(context);
        List<GeneratedTournament> tournaments = GenerateTournaments(context, venues, weightCategories);
        GenerateReservations(context, tournaments, weightCategories);
        Dictionary<int, List<GeneratedEntry>> entriesByTournamentId = GenerateEntries(context, tournaments, weightCategories);
        List<int> refereeIds = GenerateReferees(context);
        GenerateBouts(context, tournaments, entriesByTournamentId, refereeIds);
        GenerateSponsorships(context, tournaments);
    }

    private static List<GeneratedVenue> GenerateVenues(SampleGenerationContext context)
    {
        SampleRandom random = context.Random;
        GeneratedTable venuesTable = context.DataSet.AddTable("Venues", SchemaPart.Store, "Id", "Name", "City", "Location", "Capacity", "Mats");
        List<GeneratedVenue> venues = new List<GeneratedVenue>();
        List<PlacedCity> venueCities = context.Cities.Where(city => city.City.CountryCode == "ES").Take(context.Volumes.Venues * 3 / 4)
            .Concat(context.Cities.Where(city => city.City.CountryCode != "ES").Take(context.Volumes.Venues - context.Volumes.Venues * 3 / 4))
            .ToList();
        foreach (PlacedCity city in venueCities)
        {
            int venueId = venuesTable.NextId;
            string name = city.City.CountryCode == "ES" ? "Pabellón Municipal de " + city.City.Name : city.City.Name + " Sports Arena";
            venuesTable.AddRow(SqlLiteral.Integer(venueId), SqlLiteral.Text(name), SqlLiteral.Integer(city.Id),
                SqlLiteral.Point(Math.Round(city.City.Longitude + 0.01, 6), Math.Round(city.City.Latitude - 0.01, 6)),
                SqlLiteral.Integer(random.Between(5, 120) * 100), SqlLiteral.Integer(random.Between(2, 8)));
            venues.Add(new GeneratedVenue(venueId, city));
        }
        return venues;
    }

    private static List<WeightCategoryDefinition> GenerateWeightCategories(SampleGenerationContext context)
    {
        GeneratedTable categoriesTable = context.DataSet.AddTable("WeightCategories", SchemaPart.Store, "Id", "Code", "Gender", "AgeGroup", "MinKg", "MaxKg");
        List<WeightCategoryDefinition> categories = new List<WeightCategoryDefinition>();
        foreach (string ageGroup in AgeGroups)
        {
            foreach (string gender in new[] { "F", "M" })
            {
                decimal[] upperLimits = UpperLimitsByAgeGroupAndGender[(ageGroup == "U15" || ageGroup == "U18" ? ageGroup : "ADULT") + "-" + gender];
                decimal minimumKg = 0;
                for (int position = 0; position <= upperLimits.Length; position++)
                {
                    decimal? maximumKg = position < upperLimits.Length ? upperLimits[position] : null;
                    string limitText = maximumKg is null
                        ? "+" + minimumKg.ToString("0", CultureInfo.InvariantCulture)
                        : "-" + maximumKg.Value.ToString("0", CultureInfo.InvariantCulture);
                    string code = gender + "-" + ageGroup.ToUpperInvariant() + limitText;
                    WeightCategoryDefinition category = new WeightCategoryDefinition(categoriesTable.NextId, code, gender, ageGroup, minimumKg, maximumKg);
                    categoriesTable.AddRow(SqlLiteral.Integer(category.Id), SqlLiteral.Text(code), SqlLiteral.Text(gender), SqlLiteral.Text(ageGroup),
                        SqlLiteral.Number(minimumKg), SqlLiteral.OptionalNumber(maximumKg));
                    categories.Add(category);
                    minimumKg = maximumKg ?? minimumKg;
                }
            }
        }
        return categories;
    }

    private static List<GeneratedTournament> GenerateTournaments(SampleGenerationContext context, List<GeneratedVenue> venues,
        List<WeightCategoryDefinition> weightCategories)
    {
        SampleRandom random = context.Random;
        GeneratedTable tournamentsTable = context.DataSet.AddTable("Tournaments", SchemaPart.Store,
            "Id", "Name", "Venue", "StartsOn", "EndsOn", "Tier", "EntryFee", "Categories", "Sponsored");
        List<GeneratedTournament> tournaments = new List<GeneratedTournament>();
        HashSet<string> usedNames = new HashSet<string>();
        int tournamentCount = context.Volumes.TournamentsPerYear * 3;
        DateOnly firstDay = new DateOnly(2024, 1, 20);
        DateOnly lastDay = new DateOnly(2027, 2, 27);
        int daysBetweenTournaments = (lastDay.DayNumber - firstDay.DayNumber) / Math.Max(1, tournamentCount - 1);
        for (int tournamentNumber = 0; tournamentNumber < tournamentCount; tournamentNumber++)
        {
            DateOnly startsOn = firstDay.AddDays(tournamentNumber * daysBetweenTournaments);
            if (startsOn.Month == 8)
            {
                startsOn = new DateOnly(startsOn.Year, 9, 1);
            }
            startsOn = startsOn.AddDays(((int)DayOfWeek.Saturday - (int)startsOn.DayOfWeek + 7) % 7);
            string tier = Tiers[random.WeightedPosition(TierWeights)];
            GeneratedVenue venue = tier == "international" || tier == "national" ? random.Pick(venues) : random.Pick(venues.Where(candidate => candidate.City.City.CountryCode == "ES").ToList());
            List<string> ageGroups = tier switch
            {
                "club" => ["U15", "U18"],
                "regional" => ["U15", "U18", "U21"],
                "national" => ["U18", "U21", "Senior"],
                _ => ["U21", "Senior"]
            };
            if (tier != "club" && random.Chance(0.25))
            {
                ageGroups.Add("Veteran");
            }
            string cityName = venue.City.City.Name;
            string baseName = tier switch
            {
                "club" => "Torneo Social de " + cityName,
                "regional" => "Trofeo Ciudad de " + cityName,
                "national" => "Copa DrUalcman " + cityName,
                _ => cityName + " International Judo Open"
            };
            string name = baseName + " " + startsOn.Year.ToString(CultureInfo.InvariantCulture);
            int repetition = 2;
            while (!usedNames.Add(name))
            {
                name = baseName + " " + startsOn.Year.ToString(CultureInfo.InvariantCulture) + " (" + repetition + ")";
                repetition++;
            }
            List<WeightCategoryDefinition> categories = weightCategories.Where(category => ageGroups.Contains(category.AgeGroup)).ToList();
            decimal entryFee = tier switch { "club" => 10, "regional" => 15, "national" => 25, _ => 40 };
            bool sponsored = tier != "club" && random.Chance(0.75);
            GeneratedTournament tournament = new GeneratedTournament(tournamentsTable.NextId, name, tier, startsOn, startsOn.AddDays(tier == "international" ? 1 : 0),
                entryFee, categories, sponsored);
            tournamentsTable.AddRow(
                SqlLiteral.Integer(tournament.Id),
                SqlLiteral.Text(name),
                SqlLiteral.Integer(venue.Id),
                SqlLiteral.Date(tournament.StartsOn),
                SqlLiteral.Date(tournament.EndsOn),
                SqlLiteral.Text(tier),
                SqlLiteral.Number(entryFee),
                SqlLiteral.KeyList(categories.Select(category => category.Id)),
                SqlLiteral.Boolean(sponsored));
            tournaments.Add(tournament);
        }
        return tournaments;
    }

    private static void GenerateReservations(SampleGenerationContext context, List<GeneratedTournament> tournaments, List<WeightCategoryDefinition> weightCategories)
    {
        SampleRandom random = context.Random;
        GeneratedTable reservationsTable = context.DataSet.AddTable("TournamentReservations", SchemaPart.Store,
            "Id", "Tournament", "Athlete", "Category", "ReservedAt");
        List<GeneratedTournament> comingTournaments = tournaments.Where(tournament => tournament.StartsOn > SampleCalendar.LastDay).ToList();
        int reservationsPerTournament = comingTournaments.Count == 0 ? 0 : context.Volumes.Reservations / comingTournaments.Count;
        foreach (GeneratedTournament tournament in comingTournaments)
        {
            foreach ((GeneratedCustomer athlete, WeightCategoryDefinition category) in AthletesFor(context, tournament, weightCategories, reservationsPerTournament))
            {
                DateTimeOffset reservedAt = AfterSalesGenerator.LastInstant.AddMinutes(-random.Between(10, 47 * 60));
                reservationsTable.AddRow(SqlLiteral.Integer(reservationsTable.NextId), SqlLiteral.Integer(tournament.Id), SqlLiteral.Integer(athlete.Id),
                    SqlLiteral.Integer(category.Id), SqlLiteral.Timestamp(reservedAt));
            }
        }
    }

    private static Dictionary<int, List<GeneratedEntry>> GenerateEntries(SampleGenerationContext context, List<GeneratedTournament> tournaments,
        List<WeightCategoryDefinition> weightCategories)
    {
        SampleRandom random = context.Random;
        GeneratedTable entriesTable = context.DataSet.AddTable("TournamentEntries", SchemaPart.Store,
            "Id", "Tournament", "Athlete", "Category", "Club", "Fee", "EnteredAt");
        Dictionary<int, List<GeneratedEntry>> entriesByTournamentId = new Dictionary<int, List<GeneratedEntry>>();
        foreach (GeneratedTournament tournament in tournaments.Where(tournament => tournament.StartsOn <= SampleCalendar.LastDay))
        {
            int entryCount = (int)(context.Volumes.EntriesPerTournament * random.DecimalBetween(0.7m, 1.3m, 2));
            List<GeneratedEntry> entries = new List<GeneratedEntry>();
            foreach ((GeneratedCustomer athlete, WeightCategoryDefinition category) in AthletesFor(context, tournament, weightCategories, entryCount))
            {
                int entryId = entriesTable.NextId;
                DateTimeOffset enteredAt = SampleCalendar.InstantIn("Europe/Madrid", tournament.StartsOn.AddDays(-random.Between(3, 40)), random.TimeBetween(8, 23));
                entriesTable.AddRow(SqlLiteral.Integer(entryId), SqlLiteral.Integer(tournament.Id), SqlLiteral.Integer(athlete.Id),
                    SqlLiteral.Integer(category.Id), SqlLiteral.OptionalInteger(athlete.ClubId), SqlLiteral.Number(tournament.EntryFee),
                    SqlLiteral.Timestamp(enteredAt));
                GeneratedEntry entry = new GeneratedEntry(entryId, category.Id, category.Code, tournament, athlete, enteredAt);
                entries.Add(entry);
                context.TournamentEntries.Add(entry);
            }
            entriesByTournamentId[tournament.Id] = entries;
        }
        return entriesByTournamentId;
    }

    /// <summary>
    /// Athletes for a tournament, each once: customers who were already customers that day, at least eight years old, who are not white
    /// belts, in an age group of the tournament, with the category of their gender, age and weight.
    /// </summary>
    private static List<(GeneratedCustomer Athlete, WeightCategoryDefinition Category)> AthletesFor(SampleGenerationContext context,
        GeneratedTournament tournament, List<WeightCategoryDefinition> weightCategories, int athleteCount)
    {
        SampleRandom random = context.Random;
        DateTimeOffset tournamentStart = SampleCalendar.InstantIn("Europe/Madrid", tournament.StartsOn, new TimeOnly(9, 0));
        List<(GeneratedCustomer Athlete, WeightCategoryDefinition Category)> candidates = new List<(GeneratedCustomer Athlete, WeightCategoryDefinition Category)>();
        foreach (GeneratedCustomer customer in context.CustomerProfiles)
        {
            string ageGroup = WeightCategoryDefinition.AgeGroupOf(customer.BirthDate, tournament.StartsOn);
            if (customer.CreatedAt < tournamentStart && customer.Belt != "white" && tournament.StartsOn.Year - customer.BirthDate.Year >= 8
                && tournament.Categories.Any(category => category.AgeGroup == ageGroup))
            {
                WeightCategoryDefinition category = weightCategories.Single(candidate => candidate.Fits(customer.Gender, ageGroup, customer.WeightKg));
                candidates.Add((customer, category));
            }
        }
        List<(GeneratedCustomer Athlete, WeightCategoryDefinition Category)> athletes = random.SeveralOf(candidates, Math.Min(athleteCount, candidates.Count));
        return athletes;
    }

    private static List<int> GenerateReferees(SampleGenerationContext context)
    {
        SampleRandom random = context.Random;
        GeneratedTable refereesTable = context.DataSet.AddTable("Referees", SchemaPart.Store, "Id", "FirstName", "LastName", "Country", "Grade");
        List<int> refereeIds = new List<int>();
        for (int refereeNumber = 0; refereeNumber < context.Volumes.Referees; refereeNumber++)
        {
            int refereeId = refereesTable.NextId;
            string countryCode = random.Chance(0.7) ? "es" : random.Pick(context.Reference.Countries).Code.ToLowerInvariant();
            string firstName = random.Pick(random.Chance(0.4) ? context.Reference.FemaleFirstNames : context.Reference.MaleFirstNames);
            refereesTable.AddRow(SqlLiteral.Integer(refereeId), SqlLiteral.Text(firstName), SqlLiteral.Text(random.Pick(context.Reference.LastNames)),
                SqlLiteral.Text(countryCode), SqlLiteral.Text(Grades[random.WeightedPosition(GradeWeights)]));
            refereeIds.Add(refereeId);
        }
        return refereeIds;
    }

    /// <summary>The bouts of each category of each tournament, round after round until the final; a judoka with no rival in a round goes through.</summary>
    private static void GenerateBouts(SampleGenerationContext context, List<GeneratedTournament> tournaments,
        Dictionary<int, List<GeneratedEntry>> entriesByTournamentId, List<int> refereeIds)
    {
        SampleRandom random = context.Random;
        GeneratedTable boutsTable = context.DataSet.AddTable("Bouts", SchemaPart.Store,
            "Id", "Tournament", "Category", "Stage", "White", "Blue", "Winner", "Referee", "Score", "DurationSeconds", "GoldenScore");
        foreach (GeneratedTournament tournament in tournaments.Where(tournament => entriesByTournamentId.ContainsKey(tournament.Id)))
        {
            foreach (IGrouping<int, GeneratedEntry> categoryEntries in entriesByTournamentId[tournament.Id].GroupBy(entry => entry.CategoryId))
            {
                List<int> stillIn = categoryEntries.Select(entry => entry.Id).ToList();
                while (stillIn.Count > 1)
                {
                    string stage = stillIn.Count == 2 ? "final" : stillIn.Count <= 4 ? "semi-final" : stillIn.Count <= 8 ? "quarter-final"
                        : stillIn.Count <= 16 ? "round-of-16" : "pool";
                    List<int> nextRound = new List<int>();
                    for (int position = 0; position + 1 < stillIn.Count; position += 2)
                    {
                        int white = stillIn[position];
                        int blue = stillIn[position + 1];
                        int winner = random.Chance(0.5) ? white : blue;
                        bool goldenScore = random.Chance(0.15);
                        boutsTable.AddRow(
                            SqlLiteral.Integer(boutsTable.NextId),
                            SqlLiteral.Integer(tournament.Id),
                            SqlLiteral.Integer(categoryEntries.Key),
                            SqlLiteral.Text(stage),
                            SqlLiteral.Integer(white),
                            SqlLiteral.Integer(blue),
                            SqlLiteral.Integer(winner),
                            SqlLiteral.Integer(random.Pick(refereeIds)),
                            SqlLiteral.Text(goldenScore ? random.Pick(["waza-ari", "hansoku-make"]) : Scores[random.WeightedPosition(ScoreWeights)]),
                            SqlLiteral.Integer(goldenScore ? random.Between(241, 420) : random.Between(8, 240)),
                            SqlLiteral.Boolean(goldenScore));
                        nextRound.Add(winner);
                    }
                    if (stillIn.Count % 2 == 1)
                    {
                        nextRound.Add(stillIn[^1]);
                    }
                    stillIn = nextRound;
                }
            }
        }
    }

    private static void GenerateSponsorships(SampleGenerationContext context, List<GeneratedTournament> tournaments)
    {
        SampleRandom random = context.Random;
        GeneratedTable sponsorshipsTable = context.DataSet.AddTable("Sponsorships", SchemaPart.Store, "Id", "Tournament", "Products", "Amount");
        List<GeneratedProduct> competitionProducts = context.Products
            .Where(product => product.Category.Tags.Contains("competition") && !product.Discontinued)
            .ToList();
        foreach (GeneratedTournament tournament in tournaments.Where(tournament => tournament.Sponsored))
        {
            decimal amount = tournament.Tier switch { "regional" => 500, "national" => 3000, _ => 12000 } * random.Between(1, 3);
            sponsorshipsTable.AddRow(SqlLiteral.Integer(sponsorshipsTable.NextId), SqlLiteral.Integer(tournament.Id),
                SqlLiteral.KeyList(random.SeveralOf(competitionProducts, Math.Min(competitionProducts.Count, random.Between(2, 6))).Select(product => product.Id)),
                SqlLiteral.Number(amount));
        }
    }
}
