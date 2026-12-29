namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>
/// The belt, the dan and the weight of a judoka of an age, as a judo shop sees its customers: children in their first colours, adults of
/// every grade, and black belts whose dan grows with the years.
/// </summary>
public sealed record JudokaProfile(string Belt, int? Dan, decimal WeightKg)
{
    private static readonly string[] ChildBelts = ["white", "yellow", "orange"];
    private static readonly string[] YoungBelts = ["yellow", "orange", "green"];
    private static readonly string[] TeenagerBelts = ["orange", "green", "blue", "brown"];
    private static readonly string[] AdultBelts = ["white", "white", "yellow", "orange", "green", "green", "blue", "blue", "brown", "brown", "black", "black", "black"];

    public static JudokaProfile For(int age, string gender, SampleRandom random)
    {
        string belt = age < 10 ? random.Pick(ChildBelts)
            : age < 14 ? random.Pick(YoungBelts)
            : age < 18 ? random.Pick(TeenagerBelts)
            : random.Pick(AdultBelts);
        int? dan = null;
        if (belt == "black")
        {
            int highestDan = age < 25 ? 1 : age < 36 ? 2 : age < 51 ? 4 : 6;
            dan = random.Between(1, highestDan);
        }
        decimal weightKg = age < 18
            ? 20 + (age - 6) * 4 + random.DecimalBetween(-5, 8, 1)
            : gender == "F" ? random.DecimalBetween(47, 80, 1) : random.DecimalBetween(58, 112, 1);
        JudokaProfile profile = new JudokaProfile(belt, dan, weightKg);
        return profile;
    }
}
