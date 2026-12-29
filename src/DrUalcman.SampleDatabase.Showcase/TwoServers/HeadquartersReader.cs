using System.Text.Json;
using AmbesaSql.Entities.Interfaces.SQL;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.TwoServers;

public static class HeadquartersReader
{
    public static async Task<HeadquartersRead> ReadAsync(IAmbesaSqlDatabases serverOfHeadquarters)
    {
        StatementOutcome tablesOutcome = await StatementRunner.RunShownAsync(serverOfHeadquarters, TwoServersStatements.TablesOfHeadquarters);
        IReadOnlyList<HeadquartersLink> links = [];
        List<StatementOutcome> outcomes = [tablesOutcome];
        if (tablesOutcome.Succeeded)
        {
            StatementOutcome linksOutcome = await StatementRunner.RunShownAsync(serverOfHeadquarters, TwoServersStatements.LinksOfHeadquartersStatement);
            outcomes.Add(linksOutcome);
            links = LinksIn(linksOutcome);
        }
        List<HeadquartersTable> tables = JsonRows.Of(tablesOutcome.RowsJson)
            .Select(row => new HeadquartersTable(JsonRows.TextOf(row, "TABLE_NAME") ?? string.Empty, JsonRows.IntegerOf(row, "ROW_COUNT"),
                JsonRows.TextOf(row, "TABLE_COMMENT")))
            .ToList();
        HeadquartersRead read = new HeadquartersRead(outcomes, tables, links);
        return read;
    }

    public static async Task<StatementOutcome> ReadLinksAsync(IAmbesaSqlDatabases serverOfHeadquarters)
    {
        StatementOutcome linksOutcome = await StatementRunner.RunShownAsync(serverOfHeadquarters, TwoServersStatements.LinksOfHeadquartersStatement);
        return linksOutcome;
    }

    public static IReadOnlyList<HeadquartersLink> LinksIn(StatementOutcome linksOutcome)
    {
        List<HeadquartersLink> links = JsonRows.Of(linksOutcome.RowsJson).Select(LinkOf).ToList();
        return links;
    }

    private static HeadquartersLink LinkOf(JsonElement row)
    {
        HeadquartersLink link = new HeadquartersLink(
            JsonRows.TextOf(row, "LINK_NAME") ?? string.Empty,
            JsonRows.TextOf(row, "SOURCE_SERVER"),
            JsonRows.TextOf(row, "SOURCE_DATABASE"),
            JsonRows.TextOf(row, "SOURCE_EVENT"),
            JsonRows.TextOf(row, "STATUS") ?? string.Empty,
            JsonRows.IntegerOf(row, "RECEIVED"));
        return link;
    }
}
