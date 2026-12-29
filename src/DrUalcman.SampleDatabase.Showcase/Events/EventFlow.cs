using System.Globalization;
using DrUalcman.SampleDatabase.Showcase.Recognition;

namespace DrUalcman.SampleDatabase.Showcase.Events;

public sealed record EventFlow(string EventName, string SentFrom, string EventStatus, string? LinkName, string? ReceivedIn, string? LinkStatus,
    long? WaitingForTheLogic, string WhatTheLinkDoes, string InsteadInRemanso)
{
    public bool IsNotLicensed => EventStatus == CatalogStatus.NOT_LICENSED || LinkStatus == CatalogStatus.NOT_LICENSED;

    public string LinkText => LinkName is null ? "no link receives it" : $"{ReceivedIn}.{LinkName}";

    public string LinkStatusText => LinkStatus ?? "—";

    public string WaitingText => WaitingForTheLogic?.ToString(CultureInfo.InvariantCulture) ?? "—";
}
