namespace DrUalcman.SampleDatabase.Showcase.Jobs;

public static class CommunityInsteadOfJobs
{
    public const string TAKE_STOCK_JOB = "TakeStock";

    private static readonly Dictionary<string, string> WhatCommunityDidByJob = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [TAKE_STOCK_JOB] = "Community: the trigger OrderLines_take_stock, in the same INSERT of the order",
        ["SyncItems"] = "Community: the trigger ProductVariants_item, when the variant is inserted",
        ["SendSurveys"] = "Community: the surveys are inserted by the generator",
        ["AnswerBackInStock"] = "Community: a query by hand",
        ["CleanOldSessions"] = "Community: a DELETE by hand",
        ["MonthlyClosing"] = "Community: a query by hand",
        ["MorningReplenishment"] = "Community: CALL ReplenishStock by hand",
        ["NightlyBackup"] = "Community: BACKUP DATABASE by hand",
        ["SundayFullBackup"] = "Community: BACKUP DATABASE by hand"
    };

    public static string? For(string jobName)
    {
        string? whatCommunityDid = WhatCommunityDidByJob.GetValueOrDefault(jobName);
        return whatCommunityDid;
    }
}
