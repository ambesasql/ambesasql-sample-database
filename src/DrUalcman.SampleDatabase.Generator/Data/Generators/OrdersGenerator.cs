using DrUalcman.SampleDatabase.Generator.Schema;

namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>
/// The orders since January 2024, oldest first, so that the sequence OrderNumbers gives them their numbers in the order they were placed
/// (1001, 1002...): online, in a shop or through a club, each line at the price its product had that day and with the discount of a promotion
/// running then. The lines go in first, on their own, and each order takes its lines by their keys.
/// </summary>
public static class OrdersGenerator
{
    public const int FIRST_ORDER_NUMBER = 1001;
    private const int CLUB_DISCOUNT_PERCENT = 10;
    private const decimal FREE_SHIPPING_FROM = 60;

    private static readonly string[] OnlinePaymentMethods = ["card", "card", "card", "paypal", "bizum", "transfer"];
    private static readonly string[] ShopPaymentMethods = ["card", "card", "cash"];

    public static void Generate(SampleGenerationContext context)
    {
        SampleRandom random = context.Random;
        GeneratedTable linesTable = context.DataSet.AddTable("OrderLines", SchemaPart.Store, "Id", "Variant", "Quantity", "UnitPrice", "DiscountPercent");
        GeneratedTable ordersTable = context.DataSet.AddTable("Orders", SchemaPart.Store,
            "Id", "PublicId", "Customer", "Club", "Channel", "Shop", "Status", "PlacedAt", "ShippingAddress", "DeliveryZone", "ShippingCost", "Promotion",
            "Payment", "Lines");
        List<GeneratedCustomer> customersByArrival = context.CustomerProfiles.OrderBy(customer => customer.CreatedAt).ToList();
        List<DateTimeOffset> arrivals = customersByArrival.Select(customer => customer.CreatedAt).ToList();
        List<GeneratedProduct> productsByCreation = context.Products.OrderBy(product => product.CreatedAt).ToList();
        List<DateTimeOffset> productCreations = productsByCreation.Select(product => product.CreatedAt).ToList();
        HashSet<string> countriesWithShops = context.Shops.Select(shop => shop.City.City.CountryCode).ToHashSet();
        double returnChance = context.Volumes.Returns / (context.Volumes.Orders * 0.68);
        Dictionary<int, List<GeneratedVariant>> variantsByProductId = context.Variants.GroupBy(variant => variant.Product.Id)
            .ToDictionary(group => group.Key, group => group.ToList());
        foreach (DateOnly salesDay in new SalesSeasons().SalesDays(context.Volumes.Orders, random))
        {
            DateTimeOffset placedAt = SampleCalendar.InstantIn("Europe/Madrid", salesDay, random.TimeBetween(8, 22));
            int arrivedCount = Math.Max(1, CountUpTo(arrivals, placedAt));
            GeneratedCustomer customer = customersByArrival[random.Between(0, arrivedCount - 1)];
            string channel = customer.ClubId is not null && random.Chance(0.15) ? "club"
                : countriesWithShops.Contains(customer.Address.City.City.CountryCode) && random.Chance(0.3) ? "shop"
                : "online";
            GeneratedShop? shop = channel == "shop" ? NearestShop(context, customer) : null;
            GeneratedPromotion? promotion = channel == "online"
                ? context.Promotions.FirstOrDefault(candidate => candidate.ValidFrom <= salesDay && salesDay <= candidate.ValidTo)
                : null;
            List<GeneratedOrderLine> lines = new List<GeneratedOrderLine>();
            int lineCount = channel == "club" ? random.Between(2, 5) : random.Pick([1, 1, 1, 2, 2, 2, 3, 3, 4]);
            int availableProducts = CountUpTo(productCreations, placedAt);
            HashSet<int> chosenVariantIds = new HashSet<int>();
            while (lines.Count < lineCount)
            {
                GeneratedProduct product = productsByCreation[(int)(Math.Sqrt(random.Fraction()) * Math.Max(1, availableProducts))];
                GeneratedVariant variant = random.Pick(variantsByProductId[product.Id]);
                if (chosenVariantIds.Add(variant.Id))
                {
                    int quantity = channel == "club" ? random.Between(2, 12) : random.Pick([1, 1, 1, 1, 2, 2, 3]);
                    int discountPercent = channel == "club" ? CLUB_DISCOUNT_PERCENT
                        : promotion is not null && promotion.ProductIds.Contains(product.Id) ? promotion.DiscountPercent : 0;
                    lines.Add(new GeneratedOrderLine(linesTable.NextId + lines.Count, variant, quantity, product.PriceOn(placedAt) + variant.ExtraPrice,
                        discountPercent));
                }
            }
            GeneratedDeliveryZone? zone = channel == "shop" ? null : DeliveryZonesGenerator.ZoneOf(context, customer.Address);
            decimal linesTotal = lines.Sum(line => line.LineTotal);
            decimal shippingCost = zone is null || zone.CountryCode == "ES" && linesTotal >= FREE_SHIPPING_FROM ? 0 : zone.ShippingCost;
            string status = StatusOf(channel, salesDay, random);
            bool hasReturn = status == "delivered" && channel != "shop" && random.Chance(returnChance);
            if (hasReturn && lines.Count == 1 && random.Chance(0.5))
            {
                status = "returned";
            }
            GeneratedOrder order = new GeneratedOrder(ordersTable.NextId, FIRST_ORDER_NUMBER + ordersTable.Rows.Count, customer, channel, status, placedAt,
                zone, shippingCost, lines, hasReturn, shop);
            foreach (GeneratedOrderLine line in lines)
            {
                linesTable.AddRow(SqlLiteral.Integer(line.Id), SqlLiteral.Integer(line.Variant.Id), SqlLiteral.Integer(line.Quantity),
                    SqlLiteral.Number(line.UnitPrice), SqlLiteral.Integer(line.DiscountPercent));
            }
            string paymentMethod = channel == "club" ? "transfer" : random.Pick(channel == "shop" ? ShopPaymentMethods : OnlinePaymentMethods);
            string payment = status == "placed"
                ? "{\"paidWith\": \"" + paymentMethod + "\", \"paid\": false}"
                : "{\"paidWith\": \"" + paymentMethod + "\", \"paid\": true, \"reference\": \"PAY-" + random.Digits(10) + "\"}";
            ordersTable.AddRow(
                SqlLiteral.Integer(order.Id),
                SqlLiteral.Guid(random.NextGuid()),
                SqlLiteral.Integer(customer.Id),
                SqlLiteral.OptionalInteger(channel == "club" ? customer.ClubId : null),
                SqlLiteral.Text(channel),
                SqlLiteral.OptionalInteger(shop?.Id),
                SqlLiteral.Text(status),
                SqlLiteral.Timestamp(placedAt),
                SqlLiteral.OptionalInteger(zone is null ? null : customer.Address.Id),
                SqlLiteral.OptionalInteger(zone?.Id),
                SqlLiteral.Number(shippingCost),
                SqlLiteral.OptionalInteger(promotion is not null && lines.Any(line => line.DiscountPercent > 0 && channel != "club") ? promotion.Id : null),
                SqlLiteral.Json(payment),
                SqlLiteral.KeyList(lines.Select(line => line.Id)));
            context.Orders.Add(order);
        }
    }

    /// <summary>How many of the instants, sorted from the oldest, are not after the one given.</summary>
    private static int CountUpTo(List<DateTimeOffset> sortedInstants, DateTimeOffset instant)
    {
        int low = 0;
        int high = sortedInstants.Count;
        while (low < high)
        {
            int middle = (low + high) / 2;
            if (sortedInstants[middle] <= instant)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }
        return low;
    }

    private static GeneratedShop NearestShop(SampleGenerationContext context, GeneratedCustomer customer)
    {
        GeneratedShop nearestShop = context.Shops
            .OrderBy(shop => Math.Pow(shop.City.City.Longitude - customer.Address.Longitude, 2) + Math.Pow(shop.City.City.Latitude - customer.Address.Latitude, 2))
            .First();
        return nearestShop;
    }

    /// <summary>
    /// What happened to an order by now: a shop sale ends there; one sent is placed, paid, shipped and delivered within ten days. A few were
    /// cancelled.
    /// </summary>
    private static string StatusOf(string channel, DateOnly salesDay, SampleRandom random)
    {
        int daysAgo = SampleCalendar.LastDay.DayNumber - salesDay.DayNumber;
        string status = random.Chance(0.02) ? "cancelled"
            : channel == "shop" ? "delivered"
            : daysAgo < 1 ? "placed"
            : daysAgo < 2 ? "paid"
            : daysAgo < 10 ? "shipped"
            : "delivered";
        return status;
    }
}
