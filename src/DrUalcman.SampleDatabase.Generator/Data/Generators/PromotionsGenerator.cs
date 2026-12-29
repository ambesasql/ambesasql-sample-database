using System.Globalization;
using DrUalcman.SampleDatabase.Generator.Schema;

namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>The discount codes, a few weeks each from 2024 on, each for a list of products of one or two categories.</summary>
public static class PromotionsGenerator
{
    private static readonly string[] CodeWords = ["JUDO", "DOJO", "RANDORI", "IPPON", "WAZAARI", "TATAMI", "OBI", "SENSEI", "KATA", "UKEMI"];

    public static void Generate(SampleGenerationContext context)
    {
        SampleRandom random = context.Random;
        GeneratedTable promotionsTable = context.DataSet.AddTable("Promotions", SchemaPart.Store,
            "Id", "Code", "DiscountPercent", "ValidFrom", "ValidTo", "Products");
        DateOnly firstDay = new DateOnly(2024, 1, 1);
        int daysBetweenPromotions = (SampleCalendar.LastDay.DayNumber - firstDay.DayNumber) / context.Volumes.Promotions;
        for (int promotionNumber = 0; promotionNumber < context.Volumes.Promotions; promotionNumber++)
        {
            int promotionId = promotionsTable.NextId;
            DateOnly validFrom = firstDay.AddDays(promotionNumber * daysBetweenPromotions + random.Between(0, 5));
            DateOnly validTo = validFrom.AddDays(random.Between(10, 40));
            int discountPercent = random.Pick([5, 10, 10, 15, 15, 20, 25, 30]);
            string code = random.Pick(CodeWords) + discountPercent.ToString(CultureInfo.InvariantCulture) + "-" +
                validFrom.ToString("yyMM", CultureInfo.InvariantCulture) + promotionId.ToString(CultureInfo.InvariantCulture);
            CatalogueCategory category = random.Pick(context.Products).Category;
            List<GeneratedProduct> categoryProducts = context.Products
                .Where(product => product.Category.Id == category.Id || product.Category.TopCategoryPosition == category.TopCategoryPosition && random.Chance(0.2))
                .ToList();
            List<GeneratedProduct> promotedProducts = random.SeveralOf(categoryProducts, Math.Min(categoryProducts.Count, random.Between(3, 15)));
            promotionsTable.AddRow(
                SqlLiteral.Integer(promotionId),
                SqlLiteral.Text(code),
                SqlLiteral.Integer(discountPercent),
                SqlLiteral.Date(validFrom),
                SqlLiteral.Date(validTo),
                SqlLiteral.KeyList(promotedProducts.Select(product => product.Id)));
            context.Promotions.Add(new GeneratedPromotion(promotionId, discountPercent, validFrom, validTo,
                promotedProducts.Select(product => product.Id).ToHashSet()));
        }
    }
}
