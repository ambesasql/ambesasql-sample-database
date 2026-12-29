namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>A weight category: over MinKg and up to MaxKg (with no top in the last one), for a gender and an age group.</summary>
public sealed record WeightCategoryDefinition(int Id, string Code, string Gender, string AgeGroup, decimal MinKg, decimal? MaxKg)
{
    public bool Fits(string gender, string ageGroup, decimal weightKg) =>
        Gender == gender && AgeGroup == ageGroup && weightKg > MinKg && (MaxKg is null || weightKg <= MaxKg);

    /// <summary>The age group of an athlete on a day, counted by years as the function AgeGroupOf of the schema counts it.</summary>
    public static string AgeGroupOf(DateOnly birthDate, DateOnly onDay)
    {
        int years = onDay.Year - birthDate.Year;
        string ageGroup = years < 15 ? "U15" : years < 18 ? "U18" : years < 21 ? "U21" : years < 35 ? "Senior" : "Veteran";
        return ageGroup;
    }
}
