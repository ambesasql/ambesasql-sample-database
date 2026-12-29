namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>
/// The days of the sales, from January 2024, with the seasons of a judo shop: the peaks of September and January, when the courses start, a
/// quiet August, more on Saturdays, and each year about a quarter more than the one before.
/// </summary>
public sealed class SalesSeasons
{
    public static DateOnly FirstSalesDay { get; } = new DateOnly(2024, 1, 1);

    private static readonly double[] MonthWeights = [1.4, 1.0, 1.0, 0.9, 1.0, 0.9, 0.7, 0.4, 1.5, 1.2, 1.1, 1.1];
    private const double YEARLY_GROWTH = 1.25;

    private readonly List<DateOnly> Days = new List<DateOnly>();
    private readonly List<double> AccumulatedWeights = new List<double>();

    public SalesSeasons()
    {
        double accumulatedWeight = 0;
        DateOnly day = FirstSalesDay;
        while (day <= SampleCalendar.LastDay)
        {
            double dayWeight = MonthWeights[day.Month - 1] * Math.Pow(YEARLY_GROWTH, day.Year - FirstSalesDay.Year) *
                (day.DayOfWeek == DayOfWeek.Saturday ? 1.3 : day.DayOfWeek == DayOfWeek.Sunday ? 0.8 : 1.0);
            accumulatedWeight += dayWeight;
            Days.Add(day);
            AccumulatedWeights.Add(accumulatedWeight);
            day = day.AddDays(1);
        }
    }

    /// <summary>The days of as many sales as asked, oldest first.</summary>
    public List<DateOnly> SalesDays(int salesCount, SampleRandom random)
    {
        List<DateOnly> salesDays = new List<DateOnly>(salesCount);
        double totalWeight = AccumulatedWeights[^1];
        for (int saleNumber = 0; saleNumber < salesCount; saleNumber++)
        {
            int position = AccumulatedWeights.BinarySearch(random.Fraction() * totalWeight);
            salesDays.Add(Days[position >= 0 ? position : Math.Min(~position, Days.Count - 1)]);
        }
        salesDays.Sort();
        return salesDays;
    }
}
