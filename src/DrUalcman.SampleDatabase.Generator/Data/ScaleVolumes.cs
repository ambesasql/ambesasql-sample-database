using DrUalcman.SampleDatabase.Generator.Options;

namespace DrUalcman.SampleDatabase.Generator.Data;

/// <summary>
/// How many rows each scale generates (MODEL.md, section 7): full is the copy people download; small is about 1 % of it, with the same
/// reference tables (countries, cities, categories, shops, delivery zones, weight categories, settings), so that the tests build it in less than a
/// minute. The tables that hang from others (lines, variants, bouts...) follow from these.
/// </summary>
public sealed record ScaleVolumes
{
    public required int Clubs { get; init; }

    public required int Customers { get; init; }

    public required int Employees { get; init; }

    public required int CustomerAccounts { get; init; }

    public required int StaffAccounts { get; init; }

    public required int ProductsPerCategory { get; init; }

    public required int PriceChanges { get; init; }

    public required int Promotions { get; init; }

    public required int Orders { get; init; }

    public required int Returns { get; init; }

    public required int Surveys { get; init; }

    public required int Reviews { get; init; }

    public required int BackInStockAlerts { get; init; }

    public required int Carts { get; init; }

    public required int Venues { get; init; }

    public required int TournamentsPerYear { get; init; }

    public required int EntriesPerTournament { get; init; }

    public required int Reservations { get; init; }

    public required int Referees { get; init; }

    public required int SupportTickets { get; init; }

    public required int StockMovements { get; init; }

    public required int Suppliers { get; init; }

    public required int PurchaseOrders { get; init; }

    public required int AuditEntries { get; init; }

    public required int WebSessions { get; init; }

    public required int AccessLogEntries { get; init; }

    public required int PaymentCards { get; init; }

    public static ScaleVolumes For(SampleScale scale)
    {
        ScaleVolumes volumes = scale == SampleScale.Full
            ? new ScaleVolumes
            {
                Clubs = 400, Customers = 24000, Employees = 150, CustomerAccounts = 4000, StaffAccounts = 150, ProductsPerCategory = 19, PriceChanges = 2500,
                Promotions = 60, Orders = 50000, Returns = 2500, Surveys = 12000, Reviews = 15000, BackInStockAlerts = 1500, Carts = 1500, Venues = 40,
                TournamentsPerYear = 30, EntriesPerTournament = 150, Reservations = 300, Referees = 150, SupportTickets = 4000, StockMovements = 15000,
                Suppliers = 25, PurchaseOrders = 900, AuditEntries = 6000, WebSessions = 1200, AccessLogEntries = 25000, PaymentCards = 4000
            }
            : new ScaleVolumes
            {
                Clubs = 10, Customers = 240, Employees = 20, CustomerAccounts = 15, StaffAccounts = 5, ProductsPerCategory = 2, PriceChanges = 25,
                Promotions = 6, Orders = 500, Returns = 25, Surveys = 120, Reviews = 150, BackInStockAlerts = 15, Carts = 15, Venues = 5,
                TournamentsPerYear = 1, EntriesPerTournament = 40, Reservations = 10, Referees = 10, SupportTickets = 40, StockMovements = 150,
                Suppliers = 5, PurchaseOrders = 9, AuditEntries = 60, WebSessions = 12, AccessLogEntries = 250, PaymentCards = 40
            };
        return volumes;
    }
}
