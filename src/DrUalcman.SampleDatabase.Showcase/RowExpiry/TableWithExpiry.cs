using System.Globalization;
using DrUalcman.SampleDatabase.Showcase.Jobs;
using DrUalcman.SampleDatabase.Showcase.Recognition;

namespace DrUalcman.SampleDatabase.Showcase.RowExpiry;

public sealed record TableWithExpiry(string Database, string Table, long? Rows, string Column, string After, string? Target, long? RowsOfTheTarget,
    string Status, DateTimeOffset? NextPass, DateTimeOffset? LastPass, string? LastResult, string? LastError)
{
    public bool IsNotLicensed => Status == CatalogStatus.NOT_LICENSED;

    public string RowsText => Rows?.ToString("N0", CultureInfo.InvariantCulture) ?? "—";

    public string WhatHappensText => Target is null ? "deleted" : $"moved to {Target}";

    public string RowsOfTheTargetText => Target is null ? "—" : RowsOfTheTarget?.ToString("N0", CultureInfo.InvariantCulture) ?? "—";

    public string NextPassText => IsNotLicensed ? "never: the license does not run it" : CatalogTime.LocalText(NextPass);

    public string LastPassText => LastPass is null ? "not yet" : $"{CatalogTime.LocalText(LastPass)}, {LastResult}";

    public string InsteadInRemanso => RemansoInsteadOfRowExpiry.For(Table);

    public string DatabaseAndTable => $"{Database}.{Table}";
}
