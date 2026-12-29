using System.Globalization;
using DrUalcman.SampleDatabase.Generator.Schema;

namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>
/// The catalogue: the categories, the products of each leaf with their variants (sizes and colours) and their photo, the changes of their
/// prices, and the items of the warehouse, one for each variant, known by its Sku.
/// </summary>
public static class CatalogueGenerator
{
    public const string FLAGSHIP_SKU = "JG-COMP-750";
    private const int SIMILARITY_DIMENSIONS = 16;
    private const int FIRST_SERIAL = 101;

    private static readonly string[] ProductLines =
        ["Tsubame", "Arashi", "Hayate", "Yama", "Umi", "Sora", "Hikari", "Tora", "Ryu", "Kumo", "Mizu", "Hoshi", "Kiri", "Take", "Matsu", "Inazuma",
         "Kuro", "Shiro", "Nami", "Kawa"];

    private static readonly Dictionary<string, string> ColorCodes = new Dictionary<string, string>
    {
        ["white"] = "WHT", ["yellow"] = "YLW", ["orange"] = "ORG", ["green"] = "GRN", ["blue"] = "BLU", ["brown"] = "BRN", ["black"] = "BLK",
        ["red"] = "RED", ["grey"] = "GRY"
    };

    private static readonly string[] UseSentences =
    [
        "Cut with a reinforced collar, sleeves and knees, so it lasts season after season.",
        "Every grade knotted around the waist, stitched in lines that keep its shape.",
        "Light and quick to dry, for the warm-up and the hours of randori.",
        "Puzzle pieces that fit tight, with a surface that grips the feet and softens the falls.",
        "Made to protect without getting in the way of a grip.",
        "What the referees and the control table need on the day of a tournament.",
        "For carrying everything to the dojo and back.",
        "For the dojo of a club, built to take thousands of throws."
    ];

    public static void Generate(SampleGenerationContext context)
    {
        SampleRandom random = context.Random;
        GeneratedTable categoriesTable = context.DataSet.AddTable("Categories", SchemaPart.Store, "Id", "Name", "Slug", "Parent");
        foreach (CatalogueCategory category in CatalogueCategories.All)
        {
            CatalogueCategory? parent = CatalogueCategories.All.SingleOrDefault(candidate => candidate.Slug == category.ParentSlug);
            categoriesTable.AddRow(SqlLiteral.Integer(category.Id), SqlLiteral.Text(category.Name), SqlLiteral.Text(category.Slug),
                SqlLiteral.OptionalInteger(parent?.Id));
        }
        GeneratedTable variantsTable = context.DataSet.AddTable("ProductVariants", SchemaPart.Store, "Id", "Sku", "SizeCode", "Color", "ExtraPrice", "Barcode");
        GeneratedTable photosTable = context.DataSet.AddTable("ProductPhotos", SchemaPart.Store, "Id", "Photo", "Caption", "SortOrder");
        GeneratedTable productsTable = context.DataSet.AddTable("Products", SchemaPart.Store,
            "Id", "Sku", "Name", "Description", "Category", "Price", "Details", "Tags", "Similarity", "Discontinued", "Variants", "Photos", "CreatedAt");
        GeneratedTable itemsTable = context.DataSet.AddTable("Items", SchemaPart.Warehouse, "Id", "Sku", "Name", "WeightGrams");
        foreach (CatalogueCategory category in CatalogueCategories.All.Where(candidate => candidate.IsLeaf))
        {
            for (int productPosition = 0; productPosition < context.Volumes.ProductsPerCategory; productPosition++)
            {
                AddProduct(context, category, productPosition, variantsTable, photosTable, productsTable, itemsTable);
            }
        }
        GeneratePriceHistory(context);
    }

    private static void AddProduct(SampleGenerationContext context, CatalogueCategory category, int productPosition, GeneratedTable variantsTable,
        GeneratedTable photosTable, GeneratedTable productsTable, GeneratedTable itemsTable)
    {
        SampleRandom random = context.Random;
        bool isTheFlagship = category.SkuCode == "JG-COMP" && productPosition == 0;
        int? fabricGsm = category.MinimumFabricGsm is null
            ? null
            : isTheFlagship ? 750 : random.Between(category.MinimumFabricGsm.Value / 50, category.MaximumFabricGsm!.Value / 50) * 50;
        string productLine = ProductLines[(productPosition + category.Id) % ProductLines.Length];
        string name = productLine + " " + category.ProductNoun + (fabricGsm is null ? "" : " " + fabricGsm);
        string sku = isTheFlagship ? FLAGSHIP_SKU : category.SkuCode + "-" + (FIRST_SERIAL + productPosition);
        decimal price = RoundedPrice(random.DecimalBetween(category.MinimumPrice, category.MaximumPrice, 2));
        int weightGrams = random.Between(category.MinimumWeightGrams, category.MaximumWeightGrams);
        string material = random.Pick(category.Materials);
        bool approvedForCompetition = isTheFlagship || random.Chance(category.CompetitionApprovedChance);
        DateOnly createdOn = productPosition == 0
            ? SampleCalendar.CompanyFoundedOn
            : random.GrowingDateBetween(SampleCalendar.CompanyFoundedOn, SampleCalendar.LastDay.AddDays(-30));
        DateTimeOffset createdAt = SampleCalendar.InstantIn("Europe/Madrid", createdOn, random.TimeBetween(9, 18));
        bool discontinued = !isTheFlagship && random.Chance(0.05);
        GeneratedProduct product = new GeneratedProduct(productsTable.NextId, sku, name, category, price, weightGrams, createdAt, discontinued);

        List<string> colors = random.SeveralOf(category.Colors, category.Colors.Count == 1 ? 1 : random.Between(1, Math.Min(2, category.Colors.Count)));
        List<int> variantIds = new List<int>();
        foreach (string color in colors)
        {
            foreach (string size in category.Sizes)
            {
                int variantId = variantsTable.NextId;
                string variantSku = sku + "-" + size + "-" + ColorCodes[color];
                decimal extraPrice = (size == "190" || size == "200") && category.SkuCode!.StartsWith("JG-", StringComparison.Ordinal) ? 10 : 0;
                variantsTable.AddRow(SqlLiteral.Integer(variantId), SqlLiteral.Text(variantSku), SqlLiteral.Text(size), SqlLiteral.Text(color),
                    SqlLiteral.Number(extraPrice), SqlLiteral.Text(BarcodeOf(variantId)));
                int itemId = itemsTable.NextId;
                itemsTable.AddRow(SqlLiteral.Integer(itemId), SqlLiteral.Text(variantSku), SqlLiteral.Text(name + " " + size + " " + color),
                    SqlLiteral.Integer(weightGrams));
                GeneratedVariant variant = new GeneratedVariant(variantId, variantSku, product, size, color, extraPrice, itemId);
                context.Variants.Add(variant);
                variantIds.Add(variantId);
            }
        }
        int photoId = photosTable.NextId;
        photosTable.AddRow(SqlLiteral.Integer(photoId), SqlLiteral.Blob(ProductPhotoPainter.Paint(colors[0], product.Id)),
            SqlLiteral.Text(name + ", " + colors[0]), SqlLiteral.Integer(1));

        List<string> tags = category.Tags.ToList();
        if (approvedForCompetition && !tags.Contains("competition"))
        {
            tags.Add("competition");
        }
        if (createdOn > SampleCalendar.LastDay.AddDays(-180))
        {
            tags.Add("new");
        }
        string details = "{" +
            "\"material\": " + SqlLiteral.JsonText(material) +
            ", \"weightGrams\": " + weightGrams.ToString(CultureInfo.InvariantCulture) +
            (fabricGsm is null ? "" : ", \"weightGsm\": " + fabricGsm.Value.ToString(CultureInfo.InvariantCulture)) +
            ", \"approvedForCompetition\": " + (approvedForCompetition ? "true" : "false") +
            ", \"care\": " + SqlLiteral.JsonText(material.Contains("cotton", StringComparison.Ordinal) ? "wash at 30 degrees, do not tumble dry" : "wipe clean") +
            "}";
        string description = name + ". Made of " + material + (fabricGsm is null ? "" : ", " + fabricGsm + " g/m2") + ". " +
            UseSentences[category.TopCategoryPosition] + (approvedForCompetition ? " Approved for competition." : "");
        productsTable.AddRow(
            SqlLiteral.Integer(product.Id),
            SqlLiteral.Text(sku),
            SqlLiteral.Text(name),
            SqlLiteral.Text(description),
            SqlLiteral.Integer(category.Id),
            SqlLiteral.Number(price),
            SqlLiteral.Json(details),
            SqlLiteral.TextArray(tags),
            SqlLiteral.Vector(SimilarityOf(category, price, random)),
            SqlLiteral.Boolean(discontinued),
            SqlLiteral.KeyList(variantIds),
            SqlLiteral.KeyList([photoId]),
            SqlLiteral.Timestamp(createdAt));
        context.Products.Add(product);
    }

    /// <summary>
    /// The changes of the prices: each change falls on a product at random, and the changes of a product go backwards from the price it has
    /// now, so that the last one ends at it.
    /// </summary>
    private static void GeneratePriceHistory(SampleGenerationContext context)
    {
        SampleRandom random = context.Random;
        Dictionary<GeneratedProduct, List<DateTimeOffset>> changeInstantsByProduct = new Dictionary<GeneratedProduct, List<DateTimeOffset>>();
        for (int changeNumber = 0; changeNumber < context.Volumes.PriceChanges; changeNumber++)
        {
            GeneratedProduct product = random.Pick(context.Products);
            DateOnly changedOn = random.DateBetween(DateOnly.FromDateTime(product.CreatedAt.Date).AddDays(30), SampleCalendar.LastDay);
            DateTimeOffset changedAt = SampleCalendar.InstantIn("Europe/Madrid", changedOn, random.TimeBetween(8, 9));
            if (!changeInstantsByProduct.TryGetValue(product, out List<DateTimeOffset>? changeInstants))
            {
                changeInstants = new List<DateTimeOffset>();
                changeInstantsByProduct[product] = changeInstants;
            }
            changeInstants.Add(changedAt);
        }
        List<(GeneratedProduct Product, GeneratedPriceChange Change)> allChanges = new List<(GeneratedProduct Product, GeneratedPriceChange Change)>();
        foreach (KeyValuePair<GeneratedProduct, List<DateTimeOffset>> productChanges in changeInstantsByProduct)
        {
            List<DateTimeOffset> newestFirst = productChanges.Value.OrderByDescending(instant => instant).ToList();
            List<GeneratedPriceChange> changesNewestFirst = new List<GeneratedPriceChange>();
            decimal newPrice = productChanges.Key.Price;
            foreach (DateTimeOffset changedAt in newestFirst)
            {
                decimal oldPrice = RoundedPrice(newPrice * (1 - random.DecimalBetween(-0.12m, 0.12m, 3)));
                if (oldPrice == newPrice)
                {
                    oldPrice = newPrice + 1;
                }
                changesNewestFirst.Add(new GeneratedPriceChange(changedAt, oldPrice, newPrice));
                newPrice = oldPrice;
            }
            changesNewestFirst.Reverse();
            productChanges.Key.AddPriceChangesOldestFirst(changesNewestFirst);
            allChanges.AddRange(changesNewestFirst.Select(change => (productChanges.Key, change)));
        }
        GeneratedTable priceHistoryTable = context.DataSet.AddTable("PriceHistory", SchemaPart.Store, "Id", "Product", "OldPrice", "NewPrice", "ChangedAt");
        foreach ((GeneratedProduct product, GeneratedPriceChange change) in allChanges.OrderBy(productChange => productChange.Change.ChangedAt).ThenBy(productChange => productChange.Product.Id))
        {
            priceHistoryTable.AddRow(SqlLiteral.Integer(priceHistoryTable.NextId), SqlLiteral.Integer(product.Id), SqlLiteral.Number(change.OldPrice),
                SqlLiteral.Number(change.NewPrice), SqlLiteral.Timestamp(change.ChangedAt));
        }
    }

    /// <summary>A price as a shop writes it: ending in .90, or in .95 under ten euros.</summary>
    private static decimal RoundedPrice(decimal price)
    {
        decimal roundedPrice = price < 10 ? Math.Floor(price) + 0.95m : Math.Floor(price) + 0.90m;
        return roundedPrice;
    }

    /// <summary>An EAN-13 of the range 20-29, which GS1 leaves for use inside a company, with its check digit.</summary>
    private static string BarcodeOf(int variantId)
    {
        string firstTwelveDigits = "20" + variantId.ToString("D10", CultureInfo.InvariantCulture);
        int sum = 0;
        for (int position = 0; position < 12; position++)
        {
            int digit = firstTwelveDigits[position] - '0';
            sum += position % 2 == 0 ? digit : digit * 3;
        }
        string barcode = firstTwelveDigits + ((10 - sum % 10) % 10).ToString(CultureInfo.InvariantCulture);
        return barcode;
    }

    /// <summary>
    /// What makes two products similar: their top category, their leaf and how expensive they are, with a little noise, so that the products of
    /// the same leaf and price are the nearest.
    /// </summary>
    private static double[] SimilarityOf(CatalogueCategory category, decimal price, SampleRandom random)
    {
        double[] similarity = new double[SIMILARITY_DIMENSIONS];
        similarity[category.TopCategoryPosition] = 0.8;
        similarity[8 + category.Id % 6] = 0.5;
        double priceLevel = (double)((price - category.MinimumPrice) / Math.Max(1, category.MaximumPrice - category.MinimumPrice));
        similarity[14] = priceLevel;
        similarity[15] = 1 - priceLevel;
        for (int dimension = 0; dimension < SIMILARITY_DIMENSIONS; dimension++)
        {
            similarity[dimension] = Math.Round(similarity[dimension] + random.Fraction() * 0.1, 4);
        }
        return similarity;
    }
}
