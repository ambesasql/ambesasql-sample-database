using System.Text.Json;
using AmbesaSql.Entities.Interfaces.SQL;
using DrUalcman.SampleDatabase.Showcase.Activity;
using DrUalcman.SampleDatabase.Showcase.Jobs;
using DrUalcman.SampleDatabase.Showcase.Statements;

namespace DrUalcman.SampleDatabase.Showcase.Events;

public static class EventsReader
{
    public static async Task<EventFlowsRead> ReadFlowsAsync(IAmbesaSqlDatabases engineDatabases, IReadOnlyList<string> databaseNames)
    {
        StatementOutcome eventsOutcome = await StatementRunner.RunShownAsync(engineDatabases, EventStatements.Events(databaseNames));
        StatementOutcome linksOutcome = await StatementRunner.RunShownAsync(engineDatabases, EventStatements.Links(databaseNames));
        IReadOnlyList<JsonElement> links = JsonRows.Of(linksOutcome.RowsJson);
        List<EventFlow> flows = [];
        foreach (JsonElement eventRow in JsonRows.Of(eventsOutcome.RowsJson))
        {
            flows.AddRange(FlowsOf(eventRow, links));
        }
        EventFlowsRead read = new EventFlowsRead([eventsOutcome, linksOutcome], flows);
        return read;
    }

    public static async Task<EventLogRead> ReadLogAsync(IAmbesaSqlDatabases engineDatabases, IReadOnlyList<string> databaseNames)
    {
        List<StatementOutcome> outcomes = [];
        List<EventLogEntry> entries = [];
        foreach (string databaseName in databaseNames)
        {
            StatementOutcome outcome = await StatementRunner.RunShownAsync(engineDatabases, EventStatements.LogOf(databaseName));
            outcomes.Add(outcome);
            entries.AddRange(JsonRows.Of(outcome.RowsJson).Select(row => EntryOf(databaseName, row)));
        }
        List<EventLogEntry> newestFirst = entries.OrderByDescending(entry => entry.LoggedAt).ToList();
        EventLogRead read = new EventLogRead(outcomes, newestFirst);
        return read;
    }

    private static IEnumerable<EventFlow> FlowsOf(JsonElement eventRow, IReadOnlyList<JsonElement> links)
    {
        string databaseName = JsonRows.TextOf(eventRow, "EVENT_CATALOG") ?? string.Empty;
        string eventName = JsonRows.TextOf(eventRow, "EVENT_NAME") ?? string.Empty;
        string eventStatus = JsonRows.TextOf(eventRow, "STATUS") ?? string.Empty;
        SampleEvent? sampleEvent = SampleEvents.Named(eventName);
        string whatTheLinkDoes = sampleEvent?.WhatTheLinkDoes ?? string.Empty;
        string insteadInRemanso = sampleEvent?.InsteadInRemanso ?? string.Empty;
        List<JsonElement> linksOfTheEvent = links
            .Where(link => string.Equals(JsonRows.TextOf(link, "SOURCE_DATABASE"), databaseName, StringComparison.OrdinalIgnoreCase)
                && string.Equals(JsonRows.TextOf(link, "SOURCE_EVENT"), eventName, StringComparison.OrdinalIgnoreCase))
            .ToList();
        List<EventFlow> flows = linksOfTheEvent.Count == 0
            ? [new EventFlow(eventName, databaseName, eventStatus, null, null, null, null, whatTheLinkDoes, insteadInRemanso)]
            : linksOfTheEvent.Select(link => new EventFlow(eventName, databaseName, eventStatus, JsonRows.TextOf(link, "LINK_NAME"),
                JsonRows.TextOf(link, "LINK_CATALOG"), JsonRows.TextOf(link, "STATUS"), JsonRows.IntegerOf(link, "RECEIVED"), whatTheLinkDoes,
                insteadInRemanso)).ToList();
        return flows;
    }

    private static EventLogEntry EntryOf(string databaseName, JsonElement row)
    {
        EventLogEntry entry = new EventLogEntry(
            databaseName,
            CatalogTime.Parse(JsonRows.TextOf(row, "LOGGED_AT")),
            JsonRows.TextOf(row, "ACTION") ?? string.Empty,
            JsonRows.TextOf(row, "EVENT_NAME"),
            JsonRows.TextOf(row, "SOURCE_DATABASE"),
            JsonRows.TextOf(row, "LINK_NAME"),
            JsonRows.TextOf(row, "TARGET_DATABASE"),
            JsonRows.IntegerOf(row, "HOPS"),
            JsonRows.IntegerOf(row, "ATTEMPTS"),
            JsonRows.TextOf(row, "ERROR"));
        return entry;
    }
}
