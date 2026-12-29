namespace DrUalcman.SampleDatabase.Showcase.RowExpiry;

public static class RemansoInsteadOfRowExpiry
{
    private const string CLEAN_OLD_SESSIONS = "Remanso: a DELETE of the job CleanOldSessions, every night";

    private static readonly Dictionary<string, string> WhatRemansoDidByTable = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["WebSessions"] = CLEAN_OLD_SESSIONS,
        ["Carts"] = CLEAN_OLD_SESSIONS,
        ["TournamentReservations"] = CLEAN_OLD_SESSIONS + " (after 7 days, not 48 hours)",
        ["AccessLog"] = "Remanso: nothing; the access log grew without end"
    };

    public static string For(string tableName)
    {
        string whatRemansoDid = WhatRemansoDidByTable.GetValueOrDefault(tableName, string.Empty);
        return whatRemansoDid;
    }
}
