namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>The 40 categories of the catalogue, the same in both scales: 8 top categories and 32 leaves, where the products are.</summary>
public static class CatalogueCategories
{
    private static readonly string[] AdultSizes = ["150", "160", "170", "180", "190", "200"];
    private static readonly string[] KidsSizes = ["100", "110", "120", "130", "140"];
    private static readonly string[] BeltSizes = ["220", "240", "260", "280", "300"];
    private static readonly string[] WearSizes = ["XS", "S", "M", "L", "XL", "XXL"];
    private static readonly string[] ProtectionSizes = ["S", "M", "L"];
    private static readonly string[] OneSize = ["ONE"];

    public static IReadOnlyList<CatalogueCategory> All { get; } = Numbered(
    [
        new CatalogueCategory("Judogis", "judogis", null),
        Leaf("Competition judogis", "competition-judogis", "judogis", "JG-COMP", "Competition Judogi", 110, 260, AdultSizes, ["white", "blue"], ["cotton"], 1800, 2400, ["judogi", "competition"], 0.9, 650, 950),
        Leaf("Training judogis", "training-judogis", "judogis", "JG-TRAI", "Training Judogi", 35, 90, AdultSizes, ["white", "blue"], ["cotton", "cotton-polyester"], 1100, 1600, ["judogi", "training"], 0, 350, 550),
        Leaf("Kids judogis", "kids-judogis", "judogis", "JG-KIDS", "Kids Judogi", 25, 45, KidsSizes, ["white"], ["cotton-polyester"], 600, 1000, ["judogi", "kids"], 0, 350, 450),
        Leaf("Judogi jackets", "judogi-jackets", "judogis", "JG-JACK", "Judogi Jacket", 30, 140, AdultSizes, ["white", "blue"], ["cotton"], 900, 1500, ["judogi"], 0.3, 450, 900),
        Leaf("Judogi trousers", "judogi-trousers", "judogis", "JG-TROU", "Judogi Trousers", 18, 80, AdultSizes, ["white", "blue"], ["cotton"], 500, 800, ["judogi"], 0.3, null, null),
        new CatalogueCategory("Belts", "belts", null),
        Leaf("Coloured belts", "coloured-belts", "belts", "BT-COLR", "Belt", 6, 15, BeltSizes, ["white", "yellow", "orange", "green", "blue", "brown"], ["cotton"], 150, 250, ["belt"], 0, null, null),
        Leaf("Black belts", "black-belts", "belts", "BT-BLCK", "Black Belt", 25, 60, BeltSizes, ["black"], ["cotton", "satin"], 250, 350, ["belt", "black-belt"], 0.5, null, null),
        Leaf("Embroidered belts", "embroidered-belts", "belts", "BT-EMBR", "Embroidered Belt", 35, 80, BeltSizes, ["black", "red"], ["satin"], 250, 350, ["belt", "embroidered"], 0, null, null),
        new CatalogueCategory("Training wear", "training-wear", null),
        Leaf("Rash guards", "rash-guards", "training-wear", "TW-RASH", "Rash Guard", 25, 55, WearSizes, ["black", "blue", "white"], ["polyester", "elastane"], 200, 300, ["training"], 0, null, null),
        Leaf("Tracksuits", "tracksuits", "training-wear", "TW-TRAC", "Tracksuit", 45, 120, WearSizes, ["black", "blue", "grey"], ["polyester"], 600, 900, ["training", "club"], 0, null, null),
        Leaf("T-shirts", "t-shirts", "training-wear", "TW-TSHI", "T-shirt", 15, 30, WearSizes, ["white", "black", "blue", "red"], ["cotton"], 150, 250, ["training"], 0, null, null),
        Leaf("Shorts", "shorts", "training-wear", "TW-SHOR", "Shorts", 20, 40, WearSizes, ["black", "grey"], ["polyester"], 200, 300, ["training"], 0, null, null),
        Leaf("Zori sandals", "zori-sandals", "training-wear", "TW-ZORI", "Zori", 12, 30, ["36-37", "38-39", "40-41", "42-43", "44-45"], ["black", "blue"], ["rubber"], 400, 600, ["dojo"], 0, null, null),
        new CatalogueCategory("Tatamis and mats", "tatamis-and-mats", null),
        Leaf("Competition tatamis", "competition-tatamis", "tatamis-and-mats", "TAT-COMP", "Competition Tatami", 70, 140, ["1X1-40MM", "1X2-40MM", "1X2-50MM"], ["blue", "yellow"], ["polyethylene foam"], 20000, 30000, ["tatami", "competition", "club"], 0.8, null, null),
        Leaf("Training tatamis", "training-tatamis", "tatamis-and-mats", "TAT-TRAI", "Training Tatami", 45, 90, ["1X1-30MM", "1X2-30MM", "1X2-40MM"], ["green", "red", "blue"], ["polyethylene foam"], 15000, 25000, ["tatami", "club"], 0, null, null),
        Leaf("Home mats", "home-mats", "tatamis-and-mats", "TAT-HOME", "Home Mat", 30, 60, ["1X1-20MM", "1X2-20MM"], ["blue", "grey"], ["eva foam"], 5000, 9000, ["tatami", "home"], 0, null, null),
        Leaf("Crash mats", "crash-mats", "tatamis-and-mats", "TAT-CRSH", "Crash Mat", 180, 450, ["100X200-20CM", "150X300-30CM"], ["blue"], ["polyurethane foam"], 15000, 40000, ["club"], 0, null, null),
        Leaf("Wall padding", "wall-padding", "tatamis-and-mats", "TAT-WALL", "Wall Pad", 80, 160, ["100X200-4CM"], ["blue", "red"], ["polyurethane foam"], 4000, 8000, ["club", "dojo"], 0, null, null),
        new CatalogueCategory("Protections", "protections", null),
        Leaf("Mouth guards", "mouth-guards", "protections", "PR-MOUT", "Mouth Guard", 8, 25, ProtectionSizes, ["black", "blue", "white"], ["silicone"], 20, 50, ["protection"], 0, null, null),
        Leaf("Knee pads", "knee-pads", "protections", "PR-KNEE", "Knee Pad", 15, 35, ProtectionSizes, ["black", "blue"], ["neoprene"], 150, 300, ["protection"], 0, null, null),
        Leaf("Elbow pads", "elbow-pads", "protections", "PR-ELBO", "Elbow Pad", 15, 30, ProtectionSizes, ["black", "blue"], ["neoprene"], 120, 250, ["protection"], 0, null, null),
        Leaf("Ear guards", "ear-guards", "protections", "PR-EARG", "Ear Guard", 20, 40, ProtectionSizes, ["black", "red"], ["eva foam"], 150, 250, ["protection"], 0, null, null),
        Leaf("Tapes and bandages", "tapes-and-bandages", "protections", "PR-TAPE", "Sports Tape", 3, 9, ["25MM", "38MM", "50MM"], ["white"], ["cotton"], 50, 200, ["protection"], 0, null, null),
        new CatalogueCategory("Referee equipment", "referee-equipment", null),
        Leaf("Referee uniforms", "referee-uniforms", "referee-equipment", "RF-UNIF", "Referee Uniform", 150, 320, WearSizes, ["black", "grey"], ["wool blend", "polyester"], 800, 1300, ["referee", "competition"], 0.6, null, null),
        Leaf("Scoreboards", "scoreboards", "referee-equipment", "RF-SCOR", "Electronic Scoreboard", 400, 1800, OneSize, ["black"], ["aluminium"], 3000, 9000, ["referee", "competition"], 0.7, null, null),
        Leaf("Timers", "timers", "referee-equipment", "RF-TIME", "Bout Timer", 60, 220, OneSize, ["black"], ["abs plastic"], 400, 1500, ["referee", "competition"], 0.7, null, null),
        Leaf("Control tables", "control-tables", "referee-equipment", "RF-TABL", "Control Table", 350, 900, OneSize, ["grey"], ["beech wood"], 15000, 30000, ["referee", "competition"], 0, null, null),
        new CatalogueCategory("Bags and accessories", "bags-and-accessories", null),
        Leaf("Sports bags", "sports-bags", "bags-and-accessories", "AC-SBAG", "Sports Bag", 30, 80, ["40L", "60L", "90L"], ["black", "blue", "red"], ["nylon", "canvas"], 800, 1500, ["accessory"], 0, null, null),
        Leaf("Backpacks", "backpacks", "bags-and-accessories", "AC-BPCK", "Backpack", 30, 70, ["25L", "35L"], ["black", "blue"], ["nylon"], 600, 1000, ["accessory"], 0, null, null),
        Leaf("Water bottles", "water-bottles", "bags-and-accessories", "AC-BOTT", "Water Bottle", 8, 20, ["500ML", "750ML", "1L"], ["blue", "black", "red"], ["tritan", "stainless steel"], 150, 350, ["accessory"], 0, null, null),
        Leaf("Patches and embroidery", "patches-and-embroidery", "bags-and-accessories", "AC-PTCH", "Patch", 4, 15, OneSize, ["white", "black", "red"], ["embroidered cotton"], 10, 30, ["accessory", "club"], 0, null, null),
        new CatalogueCategory("Dojo equipment", "dojo-equipment", null),
        Leaf("Training dummies", "training-dummies", "dojo-equipment", "DJ-DUMM", "Throwing Dummy", 120, 380, ["120CM", "150CM", "180CM"], ["black", "red", "blue"], ["synthetic leather"], 15000, 35000, ["dojo", "club"], 0, null, null)
    ]);

    private static CatalogueCategory Leaf(string name, string slug, string parentSlug, string skuCode, string productNoun, decimal minimumPrice,
        decimal maximumPrice, string[] sizes, string[] colors, string[] materials, int minimumWeightGrams, int maximumWeightGrams, string[] tags,
        double competitionApprovedChance, int? minimumFabricGsm, int? maximumFabricGsm) =>
        new CatalogueCategory(name, slug, parentSlug)
        {
            SkuCode = skuCode,
            ProductNoun = productNoun,
            MinimumPrice = minimumPrice,
            MaximumPrice = maximumPrice,
            Sizes = sizes,
            Colors = colors,
            Materials = materials,
            MinimumWeightGrams = minimumWeightGrams,
            MaximumWeightGrams = maximumWeightGrams,
            Tags = tags,
            CompetitionApprovedChance = competitionApprovedChance,
            MinimumFabricGsm = minimumFabricGsm,
            MaximumFabricGsm = maximumFabricGsm
        };

    private static IReadOnlyList<CatalogueCategory> Numbered(IReadOnlyList<CatalogueCategory> categories)
    {
        List<CatalogueCategory> numberedCategories = new List<CatalogueCategory>();
        int topCategoryPosition = -1;
        for (int position = 0; position < categories.Count; position++)
        {
            if (categories[position].ParentSlug is null)
            {
                topCategoryPosition++;
            }
            numberedCategories.Add(categories[position] with { Id = position + 1, TopCategoryPosition = topCategoryPosition });
        }
        return numberedCategories;
    }
}
