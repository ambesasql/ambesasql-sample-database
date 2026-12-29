namespace DrUalcman.SampleDatabase.Generator.Data;

/// <summary>The random values of the data, from a fixed seed: the same run gives the same data, row by row.</summary>
public sealed class SampleRandom(int seed)
{
    public const int SEED = 20261205;

    private readonly Random Generator = new Random(seed);

    public SampleRandom() : this(SEED)
    {
    }

    public int Between(int minimumInclusive, int maximumInclusive) => Generator.Next(minimumInclusive, maximumInclusive + 1);

    public double Fraction() => Generator.NextDouble();

    public bool Chance(double probability) => Generator.NextDouble() < probability;

    public T Pick<T>(IReadOnlyList<T> values) => values[Generator.Next(values.Count)];

    public decimal DecimalBetween(decimal minimum, decimal maximum, int decimals) =>
        Math.Round(minimum + (maximum - minimum) * (decimal)Generator.NextDouble(), decimals, MidpointRounding.AwayFromZero);

    public DateOnly DateBetween(DateOnly first, DateOnly last) => first.AddDays(Generator.Next(last.DayNumber - first.DayNumber + 1));

    /// <summary>A day between two, more often near the last one: the company grows, so each year has more customers than the one before.</summary>
    public DateOnly GrowingDateBetween(DateOnly first, DateOnly last)
    {
        int dayCount = last.DayNumber - first.DayNumber;
        DateOnly growingDate = first.AddDays((int)Math.Round(Math.Sqrt(Generator.NextDouble()) * dayCount));
        return growingDate;
    }

    public TimeOnly TimeBetween(int firstHour, int lastHour) => new TimeOnly(Between(firstHour, lastHour), Between(0, 59), Between(0, 59));

    public string Digits(int count)
    {
        char[] digits = new char[count];
        for (int digitIndex = 0; digitIndex < count; digitIndex++)
        {
            digits[digitIndex] = (char)('0' + Generator.Next(10));
        }
        string digitText = new string(digits);
        return digitText;
    }

    public char UpperCaseLetter() => (char)('A' + Generator.Next(26));

    /// <summary>A GUID made from the seed, so that the same run writes the same one (a version 4 GUID, as GEN_RANDOM_UUID gives).</summary>
    public Guid NextGuid()
    {
        byte[] bytes = new byte[16];
        Generator.NextBytes(bytes);
        bytes[7] = (byte)((bytes[7] & 0x0F) | 0x40);
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80);
        Guid guid = new Guid(bytes);
        return guid;
    }

    /// <summary>The position of a value chosen with the weights given: a weight twice as big is chosen twice as often.</summary>
    public int WeightedPosition(IReadOnlyList<double> weights)
    {
        double target = Generator.NextDouble() * weights.Sum();
        int position = 0;
        double accumulated = weights[0];
        while (accumulated < target && position < weights.Count - 1)
        {
            position++;
            accumulated += weights[position];
        }
        return position;
    }

    /// <summary>Several different values of a list, in the order of the list.</summary>
    public List<T> SeveralOf<T>(IReadOnlyList<T> values, int count)
    {
        List<int> chosenPositions = new List<int>();
        while (chosenPositions.Count < count && chosenPositions.Count < values.Count)
        {
            int position = Generator.Next(values.Count);
            if (!chosenPositions.Contains(position))
            {
                chosenPositions.Add(position);
            }
        }
        chosenPositions.Sort();
        List<T> chosenValues = chosenPositions.Select(position => values[position]).ToList();
        return chosenValues;
    }
}
