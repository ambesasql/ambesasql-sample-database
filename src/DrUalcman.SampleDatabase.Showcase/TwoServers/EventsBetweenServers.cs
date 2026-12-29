using DrUalcman.SampleDatabase.Showcase.Copies;
using DrUalcman.SampleDatabase.Showcase.Events;

namespace DrUalcman.SampleDatabase.Showcase.TwoServers;

public static class EventsBetweenServers
{
    public const string RECEIVED_IN = "Headquarters, on the other server";
    public const string INSTEAD_IN_REMANSO = "Nothing: events between servers are of Pleamar";

    public static IReadOnlyList<EventFlow> WithTheLinksOfHeadquarters(IReadOnlyList<EventFlow> flowsOfTheCopy, IReadOnlyList<HeadquartersLink> linksOfHeadquarters)
    {
        List<EventFlow> flows = [];
        foreach (EventFlow flow in flowsOfTheCopy)
        {
            List<HeadquartersLink> remoteLinks = linksOfHeadquarters
                .Where(link => flow.LinkName is null && string.Equals(link.SourceEvent, flow.EventName, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(link.SourceDatabase, flow.SentFrom, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (remoteLinks.Count == 0)
            {
                flows.Add(flow);
            }
            else
            {
                flows.AddRange(remoteLinks.Select(link => flow with
                {
                    LinkName = link.Name,
                    ReceivedIn = RECEIVED_IN,
                    LinkStatus = link.Status,
                    WaitingForTheLogic = link.Received,
                    WhatTheLinkDoes = WhatTheLinkDoes(link.Name),
                    InsteadInRemanso = INSTEAD_IN_REMANSO
                }));
            }
        }
        return flows;
    }

    public static string WhatTheLinkDoes(string linkName)
    {
        string whatItDoes = linkName == TwoServersStatements.DAILY_SALES_LINK
            ? $"MERGE into {TwoServersStatements.DAILY_SALES_TABLE}: the sales of the day by shop and channel"
            : $"MERGE into {TwoServersStatements.ENTRY_SUMMARIES_TABLE}: the athletes and clubs of the category of the entry";
        return whatItDoes;
    }

    public static bool IsSentToHeadquarters(EventFlow flow)
    {
        bool isSent = string.Equals(flow.SentFrom, SampleDatabaseNames.STORE, StringComparison.OrdinalIgnoreCase)
            && (flow.EventName == TwoServersStatements.DAILY_SALES_CLOSED || flow.EventName == TwoServersStatements.ENTRY_CONFIRMED);
        return isSent;
    }
}
